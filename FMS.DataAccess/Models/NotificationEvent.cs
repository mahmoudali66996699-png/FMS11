using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class NotificationEvent
{
    public int Id { get; set; }

    public int? RoomId { get; set; }

    public int? PhaseRunId { get; set; }

    public string EventType { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<EmailOutbox> EmailOutboxes { get; set; } = new List<EmailOutbox>();

    public virtual PhaseRun? PhaseRun { get; set; }

    public virtual Room? Room { get; set; }

    public virtual ICollection<UserNotification> UserNotifications { get; set; } = new List<UserNotification>();
}
