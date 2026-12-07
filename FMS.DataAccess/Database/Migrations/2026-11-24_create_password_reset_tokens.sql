-- Already applied directly against the live database on 2026-11-24.
-- Source of truth remains the database; kept here for review and history.

-- PasswordResetTokens: one row per issued recovery link.
-- token_hash stores SHA-256(raw token) only -- the raw token itself is never stored.
CREATE TABLE dbo.PasswordResetTokens
(
    id          INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    user_id     INT          NOT NULL,
    token_hash  BINARY(32)   NOT NULL,
    expires_at  DATETIME2(0) NOT NULL,
    used_at     DATETIME2(0) NULL,
    created_at  DATETIME2(0) NOT NULL CONSTRAINT DF_PasswordResetTokens_created_at DEFAULT SYSUTCDATETIME(),

    CONSTRAINT FK_PasswordResetTokens_Users
        FOREIGN KEY (user_id) REFERENCES dbo.Users(id)
);

-- Fast lookup when a raw token comes back from the user (hash it, then search here).
CREATE UNIQUE INDEX UX_PasswordResetTokens_TokenHash
    ON dbo.PasswordResetTokens(token_hash);

-- Fast lookup to invalidate a user's older, unused tokens on a new request.
CREATE INDEX IX_PasswordResetTokens_UserId
    ON dbo.PasswordResetTokens(user_id);
