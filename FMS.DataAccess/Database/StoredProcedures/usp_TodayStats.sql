-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE [dbo].[usp_TodayStats]
AS
BEGIN
    SET NOCOUNT ON;

SELECT
    COUNT(CASE WHEN TCL.voided_at IS NULL
               AND CAST(DATEADD(HOUR, 3, TCL.completed_at) AS DATE)
                 = CAST(DATEADD(HOUR, 3, SYSUTCDATETIME()) AS DATE)
          THEN 1 END)                           AS TasksCompletedToday,

    COUNT(DISTINCT CASE WHEN TCL.voided_at IS NULL
               AND CAST(DATEADD(HOUR, 3, TCL.completed_at) AS DATE)
                 = CAST(DATEADD(HOUR, 3, SYSUTCDATETIME()) AS DATE)
          THEN RTC.room_id END)                 AS RoomsWithCompletionToday

FROM TaskCompletionLog  TCL
JOIN RoomTaskColumns    RTC ON RTC.id = TCL.room_task_column_id;

END
GO
