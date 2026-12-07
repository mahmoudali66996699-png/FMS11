using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class EmailOutbox
{
    public long Id { get; set; }

    public int RecipientUserId { get; set; }

    public string MessageType { get; set; } = null!;

    public string? Payload { get; set; }

    public string Status { get; set; } = null!;

    public byte Attempts { get; set; }

    public DateTime NextAttemptAt { get; set; }

    public DateTime? LastAttemptedAt { get; set; }

    public DateTime? SentAt { get; set; }

    public virtual User RecipientUser { get; set; } = null!;
}
