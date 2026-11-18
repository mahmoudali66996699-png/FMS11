using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class RoomPhaseState
{
    public int RoomId { get; set; }

    public int? CurrentPhaseRunId { get; set; }

    public DateTime? PhaseEndsAt { get; set; }

    public virtual PhaseRun? PhaseRun { get; set; }

    public virtual Room Room { get; set; } = null!;
}
