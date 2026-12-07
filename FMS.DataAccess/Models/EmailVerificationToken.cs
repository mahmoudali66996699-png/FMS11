using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class EmailVerificationToken
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public byte[] TokenHash { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User User { get; set; } = null!;
}
