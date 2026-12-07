using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class UserNotification
{
    public long Id { get; set; }

    public int NotificationEventId { get; set; }

    public int UserId { get; set; }

    public bool IsRead { get; set; }

    public DateTime? ReadAt { get; set; }

    public DateTime DispatchAt { get; set; }

    public virtual NotificationEvent NotificationEvent { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
