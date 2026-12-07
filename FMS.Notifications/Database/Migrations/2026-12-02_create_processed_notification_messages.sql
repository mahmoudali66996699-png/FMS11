-- Idempotency store for FMS.Notifications: records every message that was
-- already handled (email sent) so a redelivered message is skipped instead
-- of sending the same email twice.
CREATE TABLE dbo.ProcessedNotificationMessages
(
    message_id   UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
    processed_at DATETIME2        NOT NULL CONSTRAINT DF_PNM_ProcessedAt DEFAULT (SYSUTCDATETIME())
);
