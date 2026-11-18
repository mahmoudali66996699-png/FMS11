-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE dbo.usp_GetStaffCompletedRooms
    @start datetime2,
    @end datetime2
AS
BEGIN
    SET NOCOUNT ON;

WITH CompletedRuns AS (
  SELECT ti.phase_run_id,
         MAX(COALESCE(l.completed_at, ti.completed_at)) AS room_completed_at
  FROM dbo.TaskInstances ti
  LEFT JOIN dbo.TaskCompletionLog l
    ON l.phase_run_id = ti.phase_run_id AND l.room_task_column_id = ti.room_task_column_id AND l.voided_at IS NULL
  WHERE ti.phase_run_id IS NOT NULL
  GROUP BY ti.phase_run_id
  HAVING SUM(CASE WHEN ti.status <> 'Done' OR ti.completed_at IS NULL THEN 1 ELSE 0 END) = 0
     AND MAX(COALESCE(l.completed_at, ti.completed_at)) >= @start
     AND MAX(COALESCE(l.completed_at, ti.completed_at)) < @end
)
SELECT DISTINCT ti.executor_id AS ExecutorId, pr.room_id AS RoomId
FROM CompletedRuns r
JOIN dbo.TaskInstances ti ON ti.phase_run_id = r.phase_run_id
JOIN dbo.PhaseRuns pr ON pr.id = r.phase_run_id
WHERE ti.executor_id IS NOT NULL;
END;
GO
