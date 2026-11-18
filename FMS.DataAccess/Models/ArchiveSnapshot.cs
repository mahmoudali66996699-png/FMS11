using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class ArchiveSnapshot
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public int? PhaseRunId { get; set; }

    public string TriggeredBy { get; set; } = null!;

    public DateTime ArchivedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public virtual ICollection<ArchiveTaskSnapshot> ArchiveTaskSnapshots { get; set; } = new List<ArchiveTaskSnapshot>();

    public virtual PhaseRun? PhaseRun { get; set; }

    public virtual Room Room { get; set; } = null!;
}
