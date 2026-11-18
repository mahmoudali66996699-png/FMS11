using System.ComponentModel.DataAnnotations;

namespace FMS.BusinessLogic.DTOs.Profiles;

public class UpdateProfileDto
{
    [Required(ErrorMessage = "Full name is required")]
    [MaxLength(150, ErrorMessage = "Full name must not exceed 150 characters")]
    public string FullName { get; set; } = null!;

    [MaxLength(100, ErrorMessage = "Job title must not exceed 100 characters")]
    public string? JobTitle { get; set; }

    [MaxLength(30, ErrorMessage = "Phone number must not exceed 30 characters")]
    public string? PhoneNumber { get; set; }
}