using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class Phase
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string Name { get; set; } = null!;

    public string PhaseType { get; set; } = null!;

    public short DurationDays { get; set; }

        public int? DurationMinutes { get; set; }

    public short DisplayOrder { get; set; }

    public virtual ICollection<PhaseRun> PhaseRunPhaseNavigations { get; set; } = new List<PhaseRun>();

    public virtual ICollection<PhaseRun> PhaseRunPhases { get; set; } = new List<PhaseRun>();

    public virtual Room Room { get; set; } = null!;
}
