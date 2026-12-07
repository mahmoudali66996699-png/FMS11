-- Already applied directly against the live database on 2026-11-24.
-- Source of truth remains the database; kept here for review and history.

-- NEWID() is non-deterministic, so SQL Server backfills a distinct value per
-- existing row instead of reusing one literal for the whole table.
ALTER TABLE dbo.Users ADD
    security_stamp UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT DF_Users_security_stamp DEFAULT NEWID();
GO
