using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class User
{
    public int Id { get; set; }

    public string Username { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    // Changes whenever the password changes, so a JWT issued before that moment
    // stops being accepted immediately instead of waiting out its expiry.
    public Guid SecurityStamp { get; set; }

    public string Role { get; set; } = null!;

    public bool IsActive { get; set; }

    public bool IsApproved { get; set; }

    // True once the user has opened the link emailed to this address, proving they own it.
    public bool EmailVerified { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    public virtual ICollection<ArchiveTaskSnapshot> ArchiveTaskSnapshots { get; set; } = new List<ArchiveTaskSnapshot>();

    public virtual ICollection<EmailOutbox> EmailOutboxes { get; set; } = new List<EmailOutbox>();

    public virtual ICollection<EmailVerificationToken> EmailVerificationTokens { get; set; } = new List<EmailVerificationToken>();

    public virtual ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();

    public virtual Profile? Profile { get; set; }

    public virtual ICollection<TaskCompletionLog> TaskCompletionLogs { get; set; } = new List<TaskCompletionLog>();

    public virtual ICollection<TaskInstance> TaskInstances { get; set; } = new List<TaskInstance>();

    public virtual ICollection<UserNotification> UserNotifications { get; set; } = new List<UserNotification>();
}
