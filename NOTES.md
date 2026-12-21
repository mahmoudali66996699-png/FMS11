# NOTES: Secure password reset + Outbox pattern

## Starting point: the vulnerability existed on main

The original task brief was right. On `main`, `AuthController` exposes an anonymous
`POST /api/auth/reset-password` (no `[Authorize]`) that takes `ResetPasswordDto` with
only `Email` and `NewPassword`. `AuthService.ResetPasswordAsync` looks the user up by
email and overwrites `PasswordHash` with no proof of ownership: anyone who knows a
registered email can take over that account. `POST /api/auth/check-email` also existed
on `main` and told the caller whether an email is registered (account enumeration).
Verified against `FMS/Controllers/AuthController.cs` and
`FMS.BusinessLogic/Services/Auth/AuthService.cs` on `main`.

An earlier version of this file claimed the token-less `reset-password` never existed
and that an admin-only `POST /api/users/{id}/reset-password` was the only reset path.
Both statements were wrong: I wrote them without checking the code. The admin endpoint
does not exist on `main`; it was added on the feature branches.

What this work changed (commit `669ce1f` and later): `check-email` was removed and
replaced by `forgot-password`, which always returns the same response whether or not
the email is registered. `reset-password` now requires a `Token` in `ResetPasswordDto`
(issued through the outbox email flow) instead of trusting an email alone. So this is
a fix for a real, exploitable hole, not only a new feature.

## Design question: what happens to JWTs issued before a password change?

**Problem.** A JWT is self-contained and stateless. Before this change, the only
per-request account check (`Program.cs`, `OnTokenValidated`) looked at `IsActive`,
`IsApproved` and `Role` — none of which change when a password is reset. So a
token issued before a password reset (including a stolen one) stayed valid for up
to its full lifetime (60 minutes), even after the legitimate user "secured" the
account by changing the password.

**Solution implemented: a security stamp.** `Users.security_stamp`
(`UNIQUEIDENTIFIER`) changes every time the password changes. The current stamp is
embedded in every issued JWT as a custom claim (`AppRoles.SecurityStampClaim`).
`OnTokenValidated` now also compares the token's stamp against the user's current
stamp and fails the token on a mismatch — the same request-time check that already
enforced `IsActive`/`IsApproved`/`Role`, extended with one more condition.

Both password-reset paths bump the stamp: `AuthService.ResetPasswordAsync` (the new
self-service flow) and `UserService.ResetPasswordAsync` (the existing admin reset).
An admin resetting a compromised account's password needed the same guarantee.

## Design decision: EmailOutbox table shape

**Context.** `EmailOutbox` existed before this task, linked to `NotificationEvent`
(room/phase notifications), but was dead code: nothing in the codebase ever wrote
to it, and the worker that does run (`NotificationWorker`) only produces in-app
`UserNotification` rows, never emails. There is no `IEmailSender` or SMTP logic
anywhere in the original codebase. This was confirmed by searching the whole
solution before changing anything.

**Options considered.**
- Extend `NotificationEvent` with a generic payload column and keep routing system
  emails (password reset) through it.
- Repurpose the existing, unused `EmailOutbox` table as a standalone, generic
  system-email outbox, dropping its link to `NotificationEvent` entirely.

**Decision: repurpose `EmailOutbox`.** A password-reset email is not a room event
and has no `RoomId`/`PhaseRunId` to hang off of; forcing it through
`NotificationEvent` would mix two unrelated concerns (room notifications vs.
system/account emails) in one table. Since `EmailOutbox` had zero real rows and zero
callers, repurposing it was a safe, zero-data-loss change: dropped
`FK_EO_Event`/`UQ_EO_Dedup`/`notification_event_id`, added `message_type` (what kind
of email), `payload` (JSON with whatever the renderer needs), and `next_attempt_at`
(drives the retry backoff). `recipient_user_id` and `FK_EO_User` were kept as-is.

**Not storing the raw token permanently.** `payload` holds the raw reset token (as
part of the reset link) only while the message is `Pending`/being retried. The
moment `EmailOutboxDispatchService` sends the email successfully, it sets
`Payload = null` before saving — the row keeps its audit trail (`Status`,
`Attempts`, `SentAt`) but no longer carries anything sensitive.

## Token design

- Raw token: `RandomNumberGenerator.GetBytes(32)` (not `Guid.NewGuid()` or
  `System.Random`) — a CSPRNG with no reserved/version bits and no connection to a
  predictable seed (time, process start), unlike the other two. See
  `PasswordResetTokenGenerator`.
- Stored value: `SHA-256` of the raw token (`PasswordResetTokens.token_hash`,
  `BINARY(32)`), never the raw token itself. Matching happens by hashing the
  incoming token and comparing hashes, not by storing anything reversible.
- Single-use + concurrency-safe: `TryClaimAsync` is one atomic
  `UPDATE ... OUTPUT ... WHERE token_hash = @hash AND used_at IS NULL` statement —
  the same pattern as `usp_TransitionPhase`'s claim-by-`UPDATE`. Whichever
  concurrent request's `UPDATE` commits first wins; the other finds `used_at`
  already set and gets zero rows back.
- Expiry is checked in `AuthService` (via an injected `TimeProvider`), not inside
  the claim SQL, specifically so it can be unit-tested with `FakeTimeProvider`
  instead of a real database or a real 30-minute wait. The claim still consumes an
  expired-but-unused token when someone tries it — harmless, since it was never
  going to succeed anyway.
- User enumeration: `forgot-password` always does the same lookup and always
  returns the same response, regardless of whether the email exists or the account
  is active. The slow part (DB writes, email composition) happens asynchronously
  in `EmailOutboxWorker`, not inside the request, which keeps the request's timing
  close to identical for both cases.

## Not implemented

The brief's optional stretch test — ten concurrent requests against a *real* SQL
Server via Testcontainers to directly prove the `UPDATE ... WHERE used_at IS NULL`
race is safe under true parallelism — was not built. It's explicitly marked
optional in the task, and the in-memory fakes used for the required tests don't
exercise real database locking, so that guarantee currently rests on SQL Server's
documented row-locking behavior for `UPDATE`, not on a test.

# NOTES: API Gateway (YARP)

## Layout

The browser talks only to `FMS.Gateway` (`http://localhost:5200`). All routing is in
`FMS.Gateway/appsettings.json` (`ReverseProxy` section), none in code:

| Incoming path | Goes to | Notes |
|---|---|---|
| `/api/auth/*` | FMS API (`:5290`) | rate limit policy `auth` |
| `/api/*` | FMS API | |
| `/hubs/*` | FMS API | YARP proxies WebSocket upgrades automatically |
| `/notifications/health` | FMS.Notifications (`:5295`) `/health` | prefix `/notifications` stripped |

`FMS.Notifications` used to be a pure Worker Service with no HTTP at all. It is now a
Web SDK project (same consumer hosted service) so it can expose `/health`.

Correlation ID: the Gateway reuses `X-Correlation-ID` if the caller sent one, otherwise
generates a GUID, forwards it to the service and returns it on the response.

CORS moved from the API to the Gateway (`Cors:AllowedOrigins` in the Gateway's
appsettings); the API no longer has a CORS policy.

## Rate limiting: Gateway vs. inside the API

- **At the Gateway** the limit is enforced once, at the single entry point, before the
  request costs the API anything (no controller, no DB, no JWT work). It protects every
  service behind it the same way, and a new service gets the same protection by adding a
  route, not code. Limits are config/ops concerns, changeable without redeploying the API.
- **Inside the API** the limit sits next to the business logic: it can use what only the
  API knows (the authenticated user, the account being attacked, e.g. "5 failed logins for
  this email"), and it still protects the API when someone bypasses the Gateway.
- Behind a gateway the API sees the Gateway's IP, not the client's, so a per-IP limit in
  the API would throttle everybody together; the Gateway sees the real client IP. (Behind
  a further load balancer/proxy, forwarded-headers handling would be needed.)
- Limits are in-memory per Gateway instance; several instances would need a shared store.
- The API's own `auth` / `scan` policies were left in place as a second layer.

## Can someone still reach the API directly, bypassing the Gateway?

**Yes.** The API still listens on `:5290` and accepts any request. Anyone who can reach
that port skips the Gateway's rate limit (unlimited password guessing against
`/api/auth/login`), the Correlation ID, and any other edge policy added later. The API's
own per-IP limiter is the only thing left in that case.

Proposed fixes (not implemented):
1. **Network isolation (preferred):** bind the API to localhost / a private network or
   docker network and publish only the Gateway's port, so the API is unreachable from
   outside.
2. **Shared secret header:** the Gateway adds a secret header (YARP request transform);
   the API rejects requests without it via middleware. Works when the network cannot be
   locked down, but the secret must be stored and rotated.
3. **mTLS** between Gateway and API.

## Task completion time showed 3 hours early (2026-12-15)

`CompletedAt` is stored in UTC, but values read from the database have no `DateTimeKind`,
so the JSON had no `Z` and the browser treated them as local time. `TaskService` and
`ViewerService` now mark them as UTC, like the Staff and Archive services already do.
No database or frontend change. Test: `ViewerAccessTests.CompletionTimesAreSentAsUtc`.

## Retry queue with TTL (2026-12-21)

The email consumer used to retry inside itself (`Task.Delay` 2s, 4s) while holding the
message, so with `prefetchCount: 1` one failing email blocked everything behind it.
Now it makes one attempt; on failure it publishes the message to a retry queue and acks
the original. Retry queues have no consumer: when `x-message-ttl` expires RabbitMQ
dead-letters the message to the `notifications` exchange (routing key `email`), which
puts it back on the main queue. The attempt count lives in the `x-retry-count` header,
so a restart cannot lose it. 1 attempt + 3 retries = 4 attempts, then the DLQ.

Publish to the retry queue first, ack second: a crash in between duplicates the message
(absorbed by `ProcessedNotificationMessages`) instead of losing it.

Backoff 10s / 30s / 90s — two ways to do it:

| | A. One queue per delay (chosen) | B. One queue, TTL set per message |
|---|---|---|
| How | `retry.10s`, `retry.30s`, `retry.90s`, each with a fixed `x-message-ttl` | one queue, `Expiration` property on each message |
| Pro | Every queue is FIFO with the same TTL, so the oldest message always expires first | Only one queue to declare |
| Con | Three queues to declare and keep identical in every service | RabbitMQ only expires from the head of the queue, so a 90s message in front holds back 10s messages behind it |

Chosen A for that reason. Not yet confirmed by an experiment on this project: B's
head-of-line blocking is documented RabbitMQ behaviour, not something I measured here.

Dev test hook: `LoggingEmailSender` throws for addresses ending in `@fail.test`.
Tests: `RetryPolicyTests` (queue order, DLQ after 3 retries, 4 attempts total).
Still to do: live run against RabbitMQ and a screenshot of the management UI.
