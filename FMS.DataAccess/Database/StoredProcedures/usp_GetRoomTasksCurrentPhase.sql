-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE [dbo].[usp_GetRoomTasksCurrentPhase]
    @RoomId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        RTC.id            AS RoomTaskColumnId,
        TI.id             AS TaskInstanceId,
        RTC.room_id       AS RoomId,
        RTC.description   AS Description,
        ISNULL(TI.status, 'Pending') AS Status,
        TI.completed_at   AS CompletedAt,
        TI.note           AS Note,
        TI.executor_id    AS ExecutorId,
        U.username         AS ExecutorName
    FROM RoomTaskColumns RTC
    LEFT JOIN RoomPhaseState RPS
        ON RPS.room_id = RTC.room_id
    LEFT JOIN TaskInstances TI
        ON TI.room_task_column_id = RTC.id
        AND TI.phase_run_id = RPS.current_phase_run_id
    LEFT JOIN Users U
        ON U.id = TI.executor_id
    WHERE RTC.room_id = @RoomId
      AND RTC.is_active = 1
    ORDER BY RTC.display_order;
END
GO
