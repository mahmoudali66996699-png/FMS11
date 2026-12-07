-- Already applied directly against the live database on 2026-11-24.
-- Source of truth remains the database; kept here for review and history.

-- EmailOutbox repurposed: generic system-email outbox, no longer tied to room/notification events.
-- The old FK_EO_Event / UQ_EO_Dedup / notification_event_id existed but were never written to by
-- any code path (NotificationWorker only ever produced UserNotification rows), so this is a
-- zero-data-loss change.

-- 1) Remove the old relationship to NotificationEvent.
ALTER TABLE dbo.EmailOutbox DROP CONSTRAINT FK_EO_Event;
GO

ALTER TABLE dbo.EmailOutbox DROP CONSTRAINT UQ_EO_Dedup;
GO

ALTER TABLE dbo.EmailOutbox DROP COLUMN notification_event_id;
GO

-- 2) Add the columns a standalone email outbox actually needs.
ALTER TABLE dbo.EmailOutbox ADD
    message_type    NVARCHAR(30)  NOT NULL,
    payload         NVARCHAR(MAX) NULL,
    next_attempt_at DATETIME2(0)  NOT NULL
        CONSTRAINT DF_EmailOutbox_next_attempt_at DEFAULT SYSUTCDATETIME();
GO
