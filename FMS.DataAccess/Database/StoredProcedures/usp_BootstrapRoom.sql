-- Exported from the live FMS SQL Server database on 2026-11-16.
-- Source of truth remains the database; keep this file in sync when the procedure changes there.
CREATE OR ALTER PROCEDURE dbo.usp_BootstrapRoom @room_id INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @now DATETIME2(0) = SYSUTCDATETIME(), @first_phase INT, @new_run_id INT;
        IF EXISTS (SELECT 1 FROM dbo.RoomPhaseState WHERE room_id = @room_id AND current_phase_run_id IS NOT NULL)
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END;
        SELECT TOP (1) @first_phase = id FROM dbo.Phases WHERE room_id=@room_id ORDER BY display_order;
        IF @first_phase IS NULL
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END;
        INSERT dbo.PhaseRuns (room_id, phase_id, run_number, phase_name_snapshot, phase_type_snapshot,
                              duration_days, duration_minutes, started_at, status)
        SELECT @room_id, id, 1, name, phase_type, duration_days, duration_minutes, @now, 'Active'
        FROM dbo.Phases WHERE id=@first_phase;
        SET @new_run_id = SCOPE_IDENTITY();
        MERGE dbo.RoomPhaseState AS target
        USING (SELECT @room_id AS room_id) AS source ON target.room_id=source.room_id
        WHEN MATCHED THEN UPDATE SET current_phase_run_id=@new_run_id,
            phase_ends_at=(SELECT ends_at FROM dbo.PhaseRuns WHERE id=@new_run_id)
        WHEN NOT MATCHED THEN INSERT (room_id,current_phase_run_id,phase_ends_at)
            VALUES (@room_id,@new_run_id,(SELECT ends_at FROM dbo.PhaseRuns WHERE id=@new_run_id));
        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
