using System;
using System.Collections.Generic;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Data;

public partial class FmsContext : DbContext
{
    public FmsContext()
    {
    }

    public FmsContext(DbContextOptions<FmsContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ArchiveSnapshot> ArchiveSnapshots { get; set; }

    public virtual DbSet<ArchiveTaskSnapshot> ArchiveTaskSnapshots { get; set; }

    public virtual DbSet<EmailOutbox> EmailOutboxes { get; set; }

    public virtual DbSet<EmailVerificationToken> EmailVerificationTokens { get; set; }

    public virtual DbSet<Floor> Floors { get; set; }

    public virtual DbSet<NotificationEvent> NotificationEvents { get; set; }

    public virtual DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

    public virtual DbSet<Phase> Phases { get; set; }

    public virtual DbSet<PhaseRun> PhaseRuns { get; set; }

    public virtual DbSet<Profile> Profiles { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<RoomPhaseState> RoomPhaseStates { get; set; }

    public virtual DbSet<RoomTaskColumn> RoomTaskColumns { get; set; }

    public virtual DbSet<TaskCompletionLog> TaskCompletionLogs { get; set; }

    public virtual DbSet<TaskInstance> TaskInstances { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserNotification> UserNotifications { get; set; }
    public virtual DbSet<RoomCategory> RoomCategories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArchiveSnapshot>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_AS");

            entity.HasIndex(e => e.ExpiresAt, "IX_AS_ExpiresAt");

            entity.HasIndex(e => new { e.RoomId, e.ArchivedAt }, "IX_AS_RoomId").IsDescending(false, true);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ArchivedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("archived_at");
            entity.Property(e => e.ExpiresAt)
                .HasPrecision(0)
                .HasColumnName("expires_at");
            entity.Property(e => e.PhaseRunId).HasColumnName("phase_run_id");
            entity.Property(e => e.RoomId).HasColumnName("room_id");
            entity.Property(e => e.TriggeredBy)
                .HasMaxLength(20)
                .HasColumnName("triggered_by");

            entity.HasOne(d => d.PhaseRun).WithMany(p => p.ArchiveSnapshots)
                .HasForeignKey(d => d.PhaseRunId)
                .HasConstraintName("FK_AS_Run");

            entity.HasOne(d => d.Room).WithMany(p => p.ArchiveSnapshots)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("FK_AS_Room");
        });

        modelBuilder.Entity<ArchiveTaskSnapshot>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_ATS");

            entity.HasIndex(e => e.ArchiveSnapshotId, "IX_ATS_SnapshotId");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ArchiveSnapshotId).HasColumnName("archive_snapshot_id");
            entity.Property(e => e.CompletedAt)
                .HasPrecision(0)
                .HasColumnName("completed_at");
            entity.Property(e => e.DisplayOrderSnap).HasColumnName("display_order_snap");
            entity.Property(e => e.EquipmentSnap)
                .HasMaxLength(300)
                .HasColumnName("equipment_snap");
            entity.Property(e => e.ExecutorId).HasColumnName("executor_id");
            entity.Property(e => e.ExecutorNameSnap)
                .HasMaxLength(150)
                .HasColumnName("executor_name_snap");
            entity.Property(e => e.Note)
                .HasMaxLength(1000)
                .HasColumnName("note");
            entity.Property(e => e.PhaseNameSnap)
                .HasMaxLength(100)
                .HasColumnName("phase_name_snap");
            entity.Property(e => e.PhaseTypeSnap)
                .HasMaxLength(10)
                .HasColumnName("phase_type_snap");
            entity.Property(e => e.RoomTaskColumnId).HasColumnName("room_task_column_id");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasColumnName("status");
            entity.Property(e => e.TaskDescriptionSnap)
                .HasMaxLength(500)
                .HasColumnName("task_description_snap");

            entity.HasOne(d => d.ArchiveSnapshot).WithMany(p => p.ArchiveTaskSnapshots)
                .HasForeignKey(d => d.ArchiveSnapshotId)
                .HasConstraintName("FK_ATS_Snapshot");

            entity.HasOne(d => d.Executor).WithMany(p => p.ArchiveTaskSnapshots)
                .HasForeignKey(d => d.ExecutorId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_ATS_Executor");
        });

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_EO");

            entity.ToTable("EmailOutbox");

            entity.HasIndex(e => new { e.Status, e.Attempts }, "IX_EO_Status").HasFilter("([status] IN ('Pending', 'Failed'))");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Attempts).HasColumnName("attempts");
            entity.Property(e => e.LastAttemptedAt)
                .HasPrecision(0)
                .HasColumnName("last_attempted_at");
            entity.Property(e => e.MessageType)
                .HasMaxLength(30)
                .HasColumnName("message_type");
            entity.Property(e => e.Payload).HasColumnName("payload");
            entity.Property(e => e.NextAttemptAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("next_attempt_at");
            entity.Property(e => e.RecipientUserId).HasColumnName("recipient_user_id");
            entity.Property(e => e.SentAt)
                .HasPrecision(0)
                .HasColumnName("sent_at");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValue("Pending")
                .HasColumnName("status");

            entity.HasOne(d => d.RecipientUser).WithMany(p => p.EmailOutboxes)
                .HasForeignKey(d => d.RecipientUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EO_User");
        });

        modelBuilder.Entity<EmailVerificationToken>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_EVT");

            entity.HasIndex(e => e.TokenHash, "UQ_EVT_TokenHash").IsUnique();

            entity.HasIndex(e => e.UserId, "IX_EVT_UserId");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.TokenHash)
                .HasMaxLength(32)
                .IsFixedLength()
                .HasColumnName("token_hash");
            entity.Property(e => e.ExpiresAt)
                .HasPrecision(0)
                .HasColumnName("expires_at");
            entity.Property(e => e.UsedAt)
                .HasPrecision(0)
                .HasColumnName("used_at");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");

            entity.HasOne(d => d.User).WithMany(p => p.EmailVerificationTokens)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_EVT_User");
        });

        modelBuilder.Entity<Floor>(entity =>
        {
            entity.HasIndex(e => e.Code, "UQ_Floors_Code").IsUnique();

            entity.HasIndex(e => e.DisplayOrder, "UQ_Floors_Order").IsUnique();

            entity.Property(e => e.Id)
                .ValueGeneratedNever()
                .HasColumnName("id");
            entity.Property(e => e.Code)
                .HasMaxLength(10)
                .HasColumnName("code");
            entity.Property(e => e.DisplayOrder).HasColumnName("display_order");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("name");
        });

        modelBuilder.Entity<NotificationEvent>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_NE");

            entity.HasIndex(e => new { e.RoomId, e.PhaseRunId, e.EventType, e.CreatedAt }, "UQ_NE_Dedup").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.EventType)
                .HasMaxLength(30)
                .HasColumnName("event_type");
            entity.Property(e => e.PhaseRunId).HasColumnName("phase_run_id");
            entity.Property(e => e.RoomId).HasColumnName("room_id");

            entity.HasOne(d => d.PhaseRun).WithMany(p => p.NotificationEvents)
                .HasForeignKey(d => d.PhaseRunId)
                .HasConstraintName("FK_NE_Run");

            entity.HasOne(d => d.Room).WithMany(p => p.NotificationEvents)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_NE_Room");
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_PRT");

            entity.HasIndex(e => e.TokenHash, "UQ_PRT_TokenHash").IsUnique();

            entity.HasIndex(e => e.UserId, "IX_PRT_UserId");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.TokenHash)
                .HasMaxLength(32)
                .IsFixedLength()
                .HasColumnName("token_hash");
            entity.Property(e => e.ExpiresAt)
                .HasPrecision(0)
                .HasColumnName("expires_at");
            entity.Property(e => e.UsedAt)
                .HasPrecision(0)
                .HasColumnName("used_at");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");

            entity.HasOne(d => d.User).WithMany(p => p.PasswordResetTokens)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_PRT_User");
        });

        modelBuilder.Entity<Phase>(entity =>
        {
            entity.HasIndex(e => e.RoomId, "IX_Phases_RoomId");

            entity.HasIndex(e => new { e.Id, e.RoomId }, "UQ_Phases_Id_Room").IsUnique();

            entity.HasIndex(e => new { e.RoomId, e.DisplayOrder }, "UQ_Phases_Order").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DisplayOrder).HasColumnName("display_order");
            entity.Property(e => e.DurationDays).HasColumnName("duration_days");
            entity.Property(e => e.DurationMinutes).HasColumnName("duration_minutes");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.PhaseType)
                .HasMaxLength(10)
                .HasColumnName("phase_type");
            entity.Property(e => e.RoomId).HasColumnName("room_id");

            entity.HasOne(d => d.Room).WithMany(p => p.Phases)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("FK_Phases_Room");
        });

        modelBuilder.Entity<PhaseRun>(entity =>
        {
            entity.HasIndex(e => e.EndsAt, "IX_PhaseRuns_Active_Ends").HasFilter("([status]='Active')");

            entity.HasIndex(e => e.PhaseId, "IX_PhaseRuns_PhaseId");

            entity.HasIndex(e => e.RoomId, "IX_PhaseRuns_RoomId");

            entity.HasIndex(e => new { e.Id, e.RoomId }, "UQ_PhaseRuns_Id_Room").IsUnique();

            entity.HasIndex(e => new { e.RoomId, e.PhaseId, e.RunNumber }, "UQ_PhaseRuns_RunNum").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.DurationDays).HasColumnName("duration_days");
            entity.Property(e => e.DurationMinutes).HasColumnName("duration_minutes");
            entity.Property(e => e.EndsAt)
                .HasPrecision(0)
                .HasComputedColumnSql("(case when [duration_minutes] IS NOT NULL then dateadd(minute,[duration_minutes],[started_at]) else dateadd(day,[duration_days],[started_at]) end)", true)
                .HasColumnName("ends_at");
            entity.Property(e => e.PhaseId).HasColumnName("phase_id");
            entity.Property(e => e.PhaseNameSnapshot)
                .HasMaxLength(100)
                .HasColumnName("phase_name_snapshot");
            entity.Property(e => e.PhaseTypeSnapshot)
                .HasMaxLength(10)
                .HasColumnName("phase_type_snapshot");
            entity.Property(e => e.RoomId).HasColumnName("room_id");
            entity.Property(e => e.RunNumber).HasColumnName("run_number");
            entity.Property(e => e.StartedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("started_at");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValue("Active")
                .HasColumnName("status");

            entity.HasOne(d => d.Phase).WithMany(p => p.PhaseRunPhases)
                .HasForeignKey(d => d.PhaseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhaseRuns_Phase");

            entity.HasOne(d => d.Room).WithMany(p => p.PhaseRuns)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("FK_PhaseRuns_Room");

            entity.HasOne(d => d.PhaseNavigation).WithMany(p => p.PhaseRunPhaseNavigations)
                .HasPrincipalKey(p => new { p.Id, p.RoomId })
                .HasForeignKey(d => new { d.PhaseId, d.RoomId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhaseRuns_Phase_Room");
        });

        modelBuilder.Entity<Profile>(entity =>
        {
            entity.HasIndex(e => e.UserId, "UQ_Profiles_UserId")
                .IsUnique()
                .HasFilter("([user_id] IS NOT NULL)");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.JobTitle)
                .HasMaxLength(100)
                .HasColumnName("job_title");
            entity.Property(e => e.PhoneNumber)
                .HasMaxLength(30)
                .HasColumnName("phone_number");
            entity.Property(e => e.ProfileImage)
                .HasMaxLength(255)
                .HasColumnName("profile_image");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithOne(p => p.Profile)
                .HasForeignKey<Profile>(d => d.UserId)
                .HasConstraintName("FK_Profiles_User");
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasIndex(e => e.FloorId, "IX_Rooms_FloorId");

            entity.HasIndex(e => new { e.FloorId, e.Name }, "UQ_Rooms_FloorName").IsUnique();

            entity.HasIndex(e => e.QrCodeToken, "UQ_Rooms_QR").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.FloorId).HasColumnName("floor_id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.QrCodeToken)
                .HasMaxLength(64)
                .HasColumnName("qr_code_token");

            entity.HasOne(d => d.Floor).WithMany(p => p.Rooms)
                .HasForeignKey(d => d.FloorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rooms_Floor");

            entity.HasIndex(e => new { e.CategoryId, e.DisplayOrder }, "IX_Rooms_CategoryId");

            entity.Property(e => e.CategoryId).HasColumnName("category_id");
            entity.Property(e => e.DisplayOrder).HasColumnName("display_order");

            entity.HasOne(d => d.Category).WithMany(p => p.Rooms)
                .HasForeignKey(d => new { d.CategoryId, d.FloorId })
                .HasPrincipalKey(p => new { p.Id, p.FloorId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rooms_Category_Floor");
        });

        modelBuilder.Entity<RoomPhaseState>(entity =>
        {
            entity.HasKey(e => e.RoomId).HasName("PK_RPS");

            entity.ToTable("RoomPhaseState");

            entity.HasIndex(e => e.PhaseEndsAt, "IX_RPS_PhaseEndsAt");

            entity.Property(e => e.RoomId)
                .ValueGeneratedNever()
                .HasColumnName("room_id");
            entity.Property(e => e.CurrentPhaseRunId).HasColumnName("current_phase_run_id");
            entity.Property(e => e.PhaseEndsAt)
                .HasPrecision(0)
                .HasColumnName("phase_ends_at");

            entity.HasOne(d => d.Room).WithOne(p => p.RoomPhaseState)
                .HasForeignKey<RoomPhaseState>(d => d.RoomId)
                .HasConstraintName("FK_RPS_Room");

            entity.HasOne(d => d.PhaseRun).WithMany(p => p.RoomPhaseStates)
                .HasPrincipalKey(p => new { p.Id, p.RoomId })
                .HasForeignKey(d => new { d.CurrentPhaseRunId, d.RoomId })
                .HasConstraintName("FK_RPS_Run_Room");
        });

        modelBuilder.Entity<RoomTaskColumn>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_RTC");

            entity.HasIndex(e => e.RoomId, "IX_RTC_RoomId");

            entity.HasIndex(e => new { e.Id, e.RoomId }, "UQ_RTC_Id_Room").IsUnique();

            entity.HasIndex(e => new { e.RoomId, e.DisplayOrder }, "UQ_RTC_Order").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Description)
                .HasMaxLength(500)
                .HasColumnName("description");
            entity.Property(e => e.DisplayOrder).HasColumnName("display_order");
           
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.RoomId).HasColumnName("room_id");
            entity.Property(e => e.ShowCompleted)
                .HasDefaultValue(true)
                .HasColumnName("show_completed");
            entity.Property(e => e.ShowExecutor)
                .HasDefaultValue(true)
                .HasColumnName("show_executor");
            entity.Property(e => e.ShowNote)
                .HasDefaultValue(true)
                .HasColumnName("show_note");
            entity.Property(e => e.ShowStatus)
                .HasDefaultValue(true)
                .HasColumnName("show_status");

            entity.HasOne(d => d.Room).WithMany(p => p.RoomTaskColumns)
                .HasForeignKey(d => d.RoomId)
                .HasConstraintName("FK_RTC_Room");
        });

        modelBuilder.Entity<TaskCompletionLog>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_TCL");

            entity.ToTable("TaskCompletionLog");

            entity.HasIndex(e => e.CompletedAt, "IX_TCL_CompletedAt");

            entity.HasIndex(e => new { e.ExecutorId, e.CompletedAt }, "IX_TCL_Executor_CompletedAt");

            entity.HasIndex(e => e.PhaseRunId, "IX_TCL_PhaseRunId");

            entity.HasIndex(e => new { e.RoomId, e.CompletedAt }, "IX_TCL_RoomId");

            entity.HasIndex(e => new { e.RoomTaskColumnId, e.PhaseRunId }, "UQ_TCL_Active")
                .IsUnique()
                .HasFilter("([voided_at] IS NULL)");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CompletedAt)
                .HasPrecision(0)
                .HasColumnName("completed_at");
            entity.Property(e => e.ExecutorId).HasColumnName("executor_id");
            entity.Property(e => e.PhaseRunId).HasColumnName("phase_run_id");
            entity.Property(e => e.RoomId).HasColumnName("room_id");
            entity.Property(e => e.RoomTaskColumnId).HasColumnName("room_task_column_id");
            entity.Property(e => e.VoidedAt)
                .HasPrecision(0)
                .HasColumnName("voided_at");

            entity.HasOne(d => d.Executor).WithMany(p => p.TaskCompletionLogs)
                .HasForeignKey(d => d.ExecutorId)
                .HasConstraintName("FK_TCL_Executor");

            entity.HasOne(d => d.PhaseRun).WithMany(p => p.TaskCompletionLogs)
                .HasForeignKey(d => d.PhaseRunId)
                .HasConstraintName("FK_TCL_Run");

            entity.HasOne(d => d.Room).WithMany(p => p.TaskCompletionLogs)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TCL_Room");

            entity.HasOne(d => d.RoomTaskColumn).WithMany(p => p.TaskCompletionLogRoomTaskColumns)
                .HasForeignKey(d => d.RoomTaskColumnId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TCL_Column");

            entity.HasOne(d => d.RoomTaskColumnNavigation).WithMany(p => p.TaskCompletionLogRoomTaskColumnNavigations)
                .HasPrincipalKey(p => new { p.Id, p.RoomId })
                .HasForeignKey(d => new { d.RoomTaskColumnId, d.RoomId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TCL_Column_Room");
        });

        modelBuilder.Entity<TaskInstance>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_TI");

            entity.HasIndex(e => e.PhaseRunId, "IX_TI_PhaseRunId");

            entity.HasIndex(e => new { e.RoomTaskColumnId, e.PhaseRunId }, "UQ_TI_Column_Run").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CompletedAt)
                .HasPrecision(0)
                .HasColumnName("completed_at");
            entity.Property(e => e.ExecutorId).HasColumnName("executor_id");
            entity.Property(e => e.Note)
                .HasMaxLength(1000)
                .HasColumnName("note");
            entity.Property(e => e.PhaseRunId).HasColumnName("phase_run_id");
            entity.Property(e => e.RoomTaskColumnId).HasColumnName("room_task_column_id");
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValue("Pending")
                .HasColumnName("status");

            entity.HasOne(d => d.Executor).WithMany(p => p.TaskInstances)
                .HasForeignKey(d => d.ExecutorId)
                .HasConstraintName("FK_TI_Executor");

            entity.HasOne(d => d.PhaseRun).WithMany(p => p.TaskInstances)
                .HasForeignKey(d => d.PhaseRunId)
                .HasConstraintName("FK_TI_Run");

            entity.HasOne(d => d.RoomTaskColumn).WithMany(p => p.TaskInstances)
                .HasForeignKey(d => d.RoomTaskColumnId)
                .HasConstraintName("FK_TI_Column");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email, "UQ_Users_Email").IsUnique();

            entity.HasIndex(e => e.Username, "UQ_Users_Username").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.Email)
                .HasMaxLength(150)
                .HasColumnName("email");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasColumnName("is_active");
            entity.Property(e => e.EmailVerified)
                .HasDefaultValue(false)
                .HasColumnName("email_verified");
            entity.Property(e => e.IsApproved).HasColumnName("is_approved");
            entity.Property(e => e.LastLoginAt)
                .HasPrecision(0)
                .HasColumnName("last_login_at");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .HasColumnName("password_hash");
            entity.Property(e => e.Role)
                .HasMaxLength(10)
                .HasColumnName("role");
            entity.Property(e => e.SecurityStamp)
                .HasDefaultValueSql("(newid())")
                .HasColumnName("security_stamp");
            entity.Property(e => e.Username)
                .HasMaxLength(50)
                .HasColumnName("username");
        });

        modelBuilder.Entity<UserNotification>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK_UN");

            entity.HasIndex(e => new { e.UserId, e.IsRead }, "IX_UN_UserId_Read");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.IsRead).HasColumnName("is_read");
            entity.Property(e => e.NotificationEventId).HasColumnName("notification_event_id");
            entity.Property(e => e.ReadAt)
                .HasPrecision(0)
                .HasColumnName("read_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");
            entity.Property(e => e.DispatchAt)
                .HasPrecision(0)
                .HasColumnName("dispatch_at");

            entity.HasOne(d => d.NotificationEvent).WithMany(p => p.UserNotifications)
                .HasForeignKey(d => d.NotificationEventId)
                .HasConstraintName("FK_UN_Event");

            entity.HasOne(d => d.User).WithMany(p => p.UserNotifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_UN_User");
        });

        modelBuilder.Entity<RoomCategory>(e =>
        {
            e.ToTable("RoomCategories");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FloorId).HasColumnName("floor_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
            

            
            e.HasAlternateKey(x => new { x.Id, x.FloorId })
             .HasName("UQ_RoomCategories_Id_Floor");

            e.HasIndex(x => new { x.FloorId, x.Name })
             .IsUnique()
             .HasDatabaseName("UQ_RoomCategories_FloorName");

            e.HasOne(x => x.Floor)
             .WithMany(f => f.Categories)
             .HasForeignKey(x => x.FloorId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        OnModelCreatingPartial(modelBuilder);

       


    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
