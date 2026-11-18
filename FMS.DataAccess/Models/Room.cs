using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class Room
{
    public int Id { get; set; }

    public int FloorId { get; set; }

    public string Name { get; set; } = null!;

    public string QrCodeToken { get; set; } = null!;

    public int CategoryId { get; set; }
    public short DisplayOrder { get; set; }
    public RoomCategory Category { get; set; } = null!;

    public virtual ICollection<ArchiveSnapshot> ArchiveSnapshots { get; set; } = new List<ArchiveSnapshot>();

    public virtual Floor Floor { get; set; } = null!;

    public virtual ICollection<NotificationEvent> NotificationEvents { get; set; } = new List<NotificationEvent>();

    public virtual ICollection<PhaseRun> PhaseRuns { get; set; } = new List<PhaseRun>();

    public virtual ICollection<Phase> Phases { get; set; } = new List<Phase>();

    public virtual RoomPhaseState? RoomPhaseState { get; set; }

    public virtual ICollection<RoomTaskColumn> RoomTaskColumns { get; set; } = new List<RoomTaskColumn>();

    public virtual ICollection<TaskCompletionLog> TaskCompletionLogs { get; set; } = new List<TaskCompletionLog>();
}
