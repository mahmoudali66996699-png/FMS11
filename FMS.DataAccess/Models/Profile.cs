using System;
using System.Collections.Generic;

namespace FMS.DataAccess.Models;

public partial class Profile
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string FullName { get; set; } = null!;

    public string? JobTitle { get; set; }

    public string? PhoneNumber { get; set; }

    public string? ProfileImage { get; set; }

    public virtual User User { get; set; } = null!;
}
