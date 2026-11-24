using System.ComponentModel.DataAnnotations;

namespace FMS.BusinessLogic.DTOs.Auth;

public class ForgotPasswordDto
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [MaxLength(254, ErrorMessage = "Email must not exceed 254 characters")]
    public string Email { get; set; } = null!;
}
