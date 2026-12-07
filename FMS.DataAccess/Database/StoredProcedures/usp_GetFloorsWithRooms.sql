-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE [dbo].[usp_GetFloorsWithRooms]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        F.id            AS FloorId,
        F.code          AS FloorCode,
        C.id            AS category_id,
        C.name          AS category_name,
        R.id            AS room_id,
        R.name          AS room_name,
        R.qr_code_token AS qr_code_token,
        PR.phase_type_snapshot AS phase_type,
        RPS.phase_ends_at   AS PhaseEndsAt,
        CAST(CASE WHEN EXISTS (
            SELECT 1
            FROM TaskInstances TI
            JOIN RoomTaskColumns RTC ON RTC.id = TI.room_task_column_id
            WHERE TI.phase_run_id = RPS.current_phase_run_id
              AND RTC.is_active = 1
              AND TI.status <> 'Done'
        ) THEN 1 ELSE 0 END AS BIT) AS HasIncompleteTasks
    FROM Floors F
    LEFT JOIN RoomCategories C   ON C.floor_id = F.id
    LEFT JOIN Rooms R            ON R.category_id = C.id
    LEFT JOIN RoomPhaseState RPS ON RPS.room_id = R.id
    LEFT JOIN PhaseRuns PR       ON PR.id = RPS.current_phase_run_id
    ORDER BY F.display_order, C.id, R.id;
END
GO
