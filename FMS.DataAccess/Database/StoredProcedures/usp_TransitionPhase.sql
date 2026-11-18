-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE dbo.usp_TransitionPhase
    @room_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @now DATETIME2(0) = SYSUTCDATETIME();
        DECLARE @old_run_id INT, @current_order SMALLINT,
                @next_phase_id INT, @new_run_id INT, @snapshot_id INT;
        DECLARE @captured TABLE (run_id INT);

        -- Claim this room only when its current run has expired.
        UPDATE dbo.RoomPhaseState
        SET phase_ends_at = NULL
        OUTPUT DELETED.current_phase_run_id INTO @captured(run_id)
        WHERE room_id = @room_id
          AND phase_ends_at <= @now
          AND current_phase_run_id IS NOT NULL;

        SELECT @old_run_id = run_id FROM @captured;
        IF @old_run_id IS NULL
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END;

        -- Order values need not start at one or be consecutive.
        SELECT @current_order = P.display_order
        FROM dbo.PhaseRuns PR
        JOIN dbo.Phases P ON P.id = PR.phase_id AND P.room_id = PR.room_id
        WHERE PR.id = @old_run_id AND PR.room_id = @room_id;

        IF @current_order IS NULL
            THROW 50001, 'The current phase could not be found for this room.', 1;

        SELECT TOP (1) @next_phase_id = id
        FROM dbo.Phases
        WHERE room_id = @room_id AND display_order > @current_order
        ORDER BY display_order;

        IF @next_phase_id IS NULL
            SELECT TOP (1) @next_phase_id = id
            FROM dbo.Phases
            WHERE room_id = @room_id
            ORDER BY display_order;

        IF @next_phase_id IS NULL
            THROW 50002, 'No phase is configured for this room.', 1;

        INSERT INTO dbo.ArchiveSnapshots
            (room_id, phase_run_id, triggered_by, archived_at, expires_at)
        VALUES
            (@room_id, @old_run_id, 'AutoPhaseTransition', @now, DATEADD(MONTH, 1, @now));
        SET @snapshot_id = CONVERT(INT, SCOPE_IDENTITY());

        INSERT INTO dbo.ArchiveTaskSnapshots
            (archive_snapshot_id, room_task_column_id,
             task_description_snap, equipment_snap, display_order_snap,
             phase_name_snap, phase_type_snap,
             status, note, completed_at, executor_id, executor_name_snap)
        SELECT @snapshot_id, RTC.id,
               RTC.description, NULL, RTC.display_order,
               PR.phase_name_snapshot, PR.phase_type_snapshot,
               COALESCE(TI.status, 'Pending'), TI.note, TI.completed_at,
               TI.executor_id, P.full_name
        FROM dbo.RoomTaskColumns RTC
        LEFT JOIN dbo.TaskInstances TI
            ON TI.room_task_column_id = RTC.id AND TI.phase_run_id = @old_run_id
        JOIN dbo.PhaseRuns PR ON PR.id = @old_run_id
        LEFT JOIN dbo.Profiles P ON P.user_id = TI.executor_id
        WHERE RTC.room_id = @room_id AND RTC.is_active = 1;

        -- Keep only the most recently completed phase for this room.
        DELETE FROM dbo.ArchiveSnapshots
        WHERE room_id = @room_id AND id <> @snapshot_id;

        UPDATE dbo.PhaseRuns SET status = 'Completed' WHERE id = @old_run_id;

        INSERT INTO dbo.PhaseRuns
            (room_id, phase_id, run_number, phase_name_snapshot,
             phase_type_snapshot, duration_days, duration_minutes, started_at, status)
        SELECT @room_id, P.id,
               ISNULL((SELECT MAX(PR.run_number) FROM dbo.PhaseRuns PR
                       WHERE PR.room_id = @room_id AND PR.phase_id = P.id), 0) + 1,
               P.name, P.phase_type, P.duration_days, P.duration_minutes, @now, 'Active'
        FROM dbo.Phases P WHERE P.id = @next_phase_id AND P.room_id = @room_id;
        SET @new_run_id = CONVERT(INT, SCOPE_IDENTITY());

        -- Each run gets blank execution records. Historical records are preserved.
        INSERT INTO dbo.TaskInstances
            (room_task_column_id, phase_run_id, status, note, completed_at, executor_id)
        SELECT id, @new_run_id, 'Pending', NULL, NULL, NULL
        FROM dbo.RoomTaskColumns
        WHERE room_id = @room_id AND is_active = 1;

        UPDATE dbo.RoomPhaseState
        SET current_phase_run_id = @new_run_id,
            phase_ends_at = (SELECT ends_at FROM dbo.PhaseRuns WHERE id = @new_run_id)
        WHERE room_id = @room_id;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
