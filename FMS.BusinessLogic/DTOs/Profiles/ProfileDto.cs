namespace FMS.BusinessLogic.DTOs.Profiles;

public class ProfileDto
{
    public int Id { get; set; }
    public int UserId { get; set; }

    // From Profile table
    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public string? PhoneNumber { get; set; }
    public string? ProfileImage { get; set; }

    // From User table (read-only here, account info)
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsApproved { get; set; }
}