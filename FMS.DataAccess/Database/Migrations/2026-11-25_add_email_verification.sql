-- Email verification at registration.
-- Source of truth remains the database; kept here for review and history.

-- 1) Users.email_verified: whether the user proved they own the address.
--    Added with DEFAULT 0 so new rows start unverified; every account that exists
--    today was already vetted and approved by an admin, so they are backfilled as verified.
ALTER TABLE dbo.Users ADD
    email_verified BIT NOT NULL
        CONSTRAINT DF_Users_email_verified DEFAULT 0;
GO

UPDATE dbo.Users SET email_verified = 1;
GO

-- 2) EmailVerificationTokens: one row per issued verification link.
--    token_hash stores SHA-256(raw token) only -- the raw token itself is never stored.
CREATE TABLE dbo.EmailVerificationTokens
(
    id          INT IDENTITY(1,1) NOT NULL,
    user_id     INT          NOT NULL,
    token_hash  BINARY(32)   NOT NULL,
    expires_at  DATETIME2(0) NOT NULL,
    used_at     DATETIME2(0) NULL,
    created_at  DATETIME2(0) NOT NULL CONSTRAINT DF_EVT_created_at DEFAULT SYSUTCDATETIME(),

    CONSTRAINT PK_EVT PRIMARY KEY (id),
    CONSTRAINT FK_EVT_User FOREIGN KEY (user_id) REFERENCES dbo.Users(id)
);
GO

-- Fast lookup when a raw token comes back from the user (hash it, then search here).
CREATE UNIQUE INDEX UQ_EVT_TokenHash ON dbo.EmailVerificationTokens(token_hash);
GO

-- Fast lookup to invalidate a user's older, unused links on a resend.
CREATE INDEX IX_EVT_UserId ON dbo.EmailVerificationTokens(user_id);
GO
