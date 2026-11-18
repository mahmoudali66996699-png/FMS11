using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class TaskInstance
{
    public int Id { get; set; }

    public int RoomTaskColumnId { get; set; }

    public int? PhaseRunId { get; set; }

    public string Status { get; set; } = null!;

    public string? Note { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int? ExecutorId { get; set; }

    public virtual User? Executor { get; set; }

    public virtual PhaseRun? PhaseRun { get; set; }

    public virtual RoomTaskColumn RoomTaskColumn { get; set; } = null!;
}
