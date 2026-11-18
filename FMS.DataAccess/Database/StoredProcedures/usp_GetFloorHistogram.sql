-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE usp_GetFloorHistogram
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        F.code AS Code,
        CAST(
            SUM(CASE WHEN TI.status = 'Done' THEN 1.0 ELSE 0 END)
            / NULLIF(COUNT(TI.id), 0) * 100
        AS DECIMAL(5,1)) AS CompletionPct
    FROM Floors F
    JOIN Rooms           R   ON R.floor_id  = F.id
    JOIN RoomPhaseState  RPS ON RPS.room_id = R.id
    JOIN RoomTaskColumns RTC ON RTC.room_id = R.id AND RTC.is_active = 1
    JOIN TaskInstances   TI  ON TI.room_task_column_id = RTC.id
                             AND TI.phase_run_id = RPS.current_phase_run_id
    GROUP BY F.id, F.code, F.display_order
    ORDER BY F.display_order;
END;
GO
