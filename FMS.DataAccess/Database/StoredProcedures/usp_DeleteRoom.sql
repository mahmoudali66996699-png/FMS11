-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE usp_DeleteRoom
    @room_id INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
    BEGIN TRY

        -- 1. Leaf tables first
        DELETE EO FROM EmailOutbox EO
            JOIN NotificationEvents NE ON EO.notification_event_id = NE.id
            WHERE NE.room_id = @room_id;

        DELETE UN FROM UserNotifications UN
            JOIN NotificationEvents NE ON UN.notification_event_id = NE.id
            WHERE NE.room_id = @room_id;

        DELETE FROM NotificationEvents WHERE room_id = @room_id;

        -- Archive cascades to ArchiveTaskSnapshots via ON DELETE CASCADE
        DELETE FROM ArchiveSnapshots WHERE room_id = @room_id;

        -- Log rows (hard delete accepted per decision)
        DELETE FROM TaskCompletionLog WHERE room_id = @room_id;

        DELETE FROM TaskInstances
            WHERE room_task_column_id IN (
                SELECT id FROM RoomTaskColumns WHERE room_id = @room_id);

        DELETE FROM RoomPhaseState WHERE room_id = @room_id;

        -- PhaseRuns references Phases (no cascade), delete runs first
        DELETE FROM PhaseRuns WHERE room_id = @room_id;

        -- Phases cascades RoomTaskColumns via room_id ON DELETE CASCADE on Rooms
        -- But we already deleted dependents, so cascade from Rooms is now safe
        DELETE FROM Rooms WHERE id = @room_id;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO
