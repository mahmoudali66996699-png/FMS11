using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class TaskCompletionLog
{
    public long Id { get; set; }

    public int RoomTaskColumnId { get; set; }

    public int RoomId { get; set; }

    public int? PhaseRunId { get; set; }

    public int? ExecutorId { get; set; }

    public DateTime CompletedAt { get; set; }

    public DateTime? VoidedAt { get; set; }

    public virtual User? Executor { get; set; }

    public virtual PhaseRun? PhaseRun { get; set; }

    public virtual Room Room { get; set; } = null!;

    public virtual RoomTaskColumn RoomTaskColumn { get; set; } = null!;

    public virtual RoomTaskColumn RoomTaskColumnNavigation { get; set; } = null!;
}
