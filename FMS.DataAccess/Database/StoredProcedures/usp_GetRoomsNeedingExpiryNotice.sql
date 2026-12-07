-- Finds rooms whose current phase ends within 2 days, still have an incomplete
-- task, and were not already notified for this exact phase run.
CREATE OR ALTER PROCEDURE dbo.usp_GetRoomsNeedingExpiryNotice
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        R.id                   AS RoomId,
        R.name                 AS RoomName,
        F.code                 AS FloorCode,
        RPS.current_phase_run_id AS PhaseRunId
    FROM Rooms R
    JOIN RoomCategories C ON C.id = R.category_id
    JOIN Floors F ON F.id = C.floor_id
    JOIN RoomPhaseState RPS ON RPS.room_id = R.id AND RPS.current_phase_run_id IS NOT NULL
    WHERE RPS.phase_ends_at <= DATEADD(DAY, 2, SYSUTCDATETIME())
      AND EXISTS (
          SELECT 1
          FROM TaskInstances TI
          JOIN RoomTaskColumns RTC ON RTC.id = TI.room_task_column_id
          WHERE TI.phase_run_id = RPS.current_phase_run_id
            AND RTC.is_active = 1
            AND TI.status <> 'Done'
      )
      AND NOT EXISTS (
          SELECT 1
          FROM NotificationEvents NE
          WHERE NE.room_id = R.id
            AND NE.phase_run_id = RPS.current_phase_run_id
            AND NE.event_type = 'IncompleteWarning24h'
      );
END
GO
