# NOTES: Secure password reset + Outbox pattern

## Starting point: no existing vulnerability

The original task brief assumes `AuthController`/`UsersController` already expose a
vulnerable, anonymous `reset-password` endpoint (`Email` + `NewPassword`, no token)
and a `check-email` endpoint that leaks which emails are registered. Neither exists
in this codebase: the only password-reset path before this change was
`POST /api/users/{id}/reset-password`, gated by `[Authorize(Roles = "Admin")]`, and
`AccountSecurityTests.ThereIsNoAnonymousPasswordResetEndpointAndUserManagementStaysAdminOnly`
asserted exactly that. So this work is a new feature built on a clean baseline, not
a fix for a live exploit — the PR description reflects that honestly instead of
describing an attack that was never possible here.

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
