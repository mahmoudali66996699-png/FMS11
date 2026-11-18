using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class ArchiveTaskSnapshot
{
    public long Id { get; set; }

    public int ArchiveSnapshotId { get; set; }

    public int? RoomTaskColumnId { get; set; }

    public string TaskDescriptionSnap { get; set; } = null!;

    public string? EquipmentSnap { get; set; }

    public short DisplayOrderSnap { get; set; }

    public string? PhaseNameSnap { get; set; }

    public string? PhaseTypeSnap { get; set; }

    public string Status { get; set; } = null!;

    public string? Note { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int? ExecutorId { get; set; }

    public string? ExecutorNameSnap { get; set; }

    public virtual ArchiveSnapshot ArchiveSnapshot { get; set; } = null!;

    public virtual User? Executor { get; set; }
}
