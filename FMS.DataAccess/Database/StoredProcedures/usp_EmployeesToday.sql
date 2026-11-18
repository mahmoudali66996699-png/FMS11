-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE [dbo].[usp_EmployeesToday]
AS
BEGIN
    SET NOCOUNT ON;

SELECT
    U.id                            AS UserId,
    U.username                      AS Username,
    COUNT(TCL.id)                   AS TasksCompleted,
    COUNT(DISTINCT RTC.room_id)     AS RoomsCompleted
FROM TaskCompletionLog  TCL
JOIN Users              U   ON U.id  = TCL.executor_id
JOIN RoomTaskColumns    RTC ON RTC.id = TCL.room_task_column_id
WHERE TCL.voided_at IS NULL
  AND CAST(DATEADD(HOUR, 3, TCL.completed_at) AS DATE)
    = CAST(DATEADD(HOUR, 3, SYSUTCDATETIME()) AS DATE)
GROUP BY U.id, U.username
ORDER BY TasksCompleted DESC;

END
GO
