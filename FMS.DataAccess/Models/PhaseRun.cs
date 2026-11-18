using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class PhaseRun
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public int PhaseId { get; set; }

    public short RunNumber { get; set; }

    public string PhaseNameSnapshot { get; set; } = null!;

    public string PhaseTypeSnapshot { get; set; } = null!;

    public short DurationDays { get; set; }

        public int? DurationMinutes { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? EndsAt { get; set; }

    public string Status { get; set; } = null!;

    public virtual ICollection<ArchiveSnapshot> ArchiveSnapshots { get; set; } = new List<ArchiveSnapshot>();

    public virtual ICollection<NotificationEvent> NotificationEvents { get; set; } = new List<NotificationEvent>();

    public virtual Phase Phase { get; set; } = null!;

    public virtual Phase PhaseNavigation { get; set; } = null!;

    public virtual Room Room { get; set; } = null!;

    public virtual ICollection<RoomPhaseState> RoomPhaseStates { get; set; } = new List<RoomPhaseState>();

    public virtual ICollection<TaskCompletionLog> TaskCompletionLogs { get; set; } = new List<TaskCompletionLog>();

    public virtual ICollection<TaskInstance> TaskInstances { get; set; } = new List<TaskInstance>();
}
