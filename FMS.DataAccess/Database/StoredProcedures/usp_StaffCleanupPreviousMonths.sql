-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE dbo.usp_StaffCleanupPreviousMonths @month_start datetime2(0)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.TaskCompletionLog WHERE completed_at < @month_start;
END;
GO
