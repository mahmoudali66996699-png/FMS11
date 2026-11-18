using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class RoomTaskColumn
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string Description { get; set; } = null!;

   

    public short DisplayOrder { get; set; }

    public bool IsActive { get; set; }

    public bool ShowStatus { get; set; }

    public bool ShowNote { get; set; }

    public bool ShowCompleted { get; set; }

    public bool ShowExecutor { get; set; }

    public virtual Room Room { get; set; } = null!;

    public virtual ICollection<TaskCompletionLog> TaskCompletionLogRoomTaskColumnNavigations { get; set; } = new List<TaskCompletionLog>();

    public virtual ICollection<TaskCompletionLog> TaskCompletionLogRoomTaskColumns { get; set; } = new List<TaskCompletionLog>();

    public virtual ICollection<TaskInstance> TaskInstances { get; set; } = new List<TaskInstance>();
}
