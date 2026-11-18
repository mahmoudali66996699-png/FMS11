-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE [dbo].[usp_DashboardFull]
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH RoomStatus AS (
    SELECT
        R.id        AS room_id,
        R.floor_id,
        COUNT(TI.id)                                             AS total_tasks,
        SUM(CASE WHEN TI.status = 'Done'    THEN 1 ELSE 0 END)  AS completed_tasks,
        SUM(CASE WHEN TI.status = 'Pending' THEN 1 ELSE 0 END)  AS pending_count
    FROM Rooms R
    LEFT JOIN RoomPhaseState  RPS ON RPS.room_id = R.id
    LEFT JOIN RoomTaskColumns RTC ON RTC.room_id = R.id AND RTC.is_active = 1
    LEFT JOIN TaskInstances   TI  ON TI.room_task_column_id = RTC.id
                                   AND TI.phase_run_id = RPS.current_phase_run_id
    GROUP BY R.id, R.floor_id
),
    FloorStats AS (
        SELECT
            F.id                                                          AS floor_id,
            F.code,
            F.display_order,
            ISNULL(SUM(RS.total_tasks), 0)                                AS total_tasks,
            ISNULL(SUM(RS.completed_tasks), 0)                            AS completed_tasks,
            ISNULL(SUM(RS.total_tasks) - SUM(RS.completed_tasks), 0)      AS pending_tasks,
            ISNULL(COUNT(RS.room_id), 0)                                  AS total_system,
            ISNULL(COUNT(CASE WHEN RS.pending_count = 0 THEN 1 END), 0)  AS completed_system,
            ISNULL(COUNT(CASE WHEN RS.pending_count > 0 THEN 1 END), 0)  AS pending_system
        FROM Floors F
        LEFT JOIN RoomStatus RS ON RS.floor_id = F.id
        GROUP BY F.id, F.code, F.display_order
    )
    SELECT
        floor_id                                                                    AS FloorId,
        code                                                                        AS Code,
        total_tasks                                                                 AS TotalTasks,
        completed_tasks                                                             AS CompletedTasks,
        pending_tasks                                                               AS PendingTasks,
        CAST(completed_tasks * 100.0 / NULLIF(total_tasks, 0)   AS DECIMAL(5,1))  AS TasksCompletionPct,
        total_system                                                                AS TotalSystem,
        completed_system                                                            AS CompletedSystem,
        pending_system                                                              AS PendingSystem,
        CAST(completed_system * 100.0 / NULLIF(total_system, 0) AS DECIMAL(5,1))  AS RoomsCompletionPct
    FROM FloorStats
    ORDER BY display_order;
END
GO
