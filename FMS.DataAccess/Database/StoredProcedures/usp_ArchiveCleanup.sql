-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE dbo.usp_ArchiveCleanup
AS
BEGIN
    SET NOCOUNT ON;
    -- Retention is determined by phase transitions, not elapsed calendar time.
    -- Kept as a no-op for compatibility with any existing callers.
END;
GO
