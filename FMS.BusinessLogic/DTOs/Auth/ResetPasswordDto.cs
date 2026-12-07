using System.ComponentModel.DataAnnotations;

namespace FMS.BusinessLogic.DTOs.Auth;

public class ResetPasswordDto
{
    [Required(ErrorMessage = "Token is required")]
    public string Token { get; set; } = null!;

    [Required(ErrorMessage = "A new password is required")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
    [MaxLength(72, ErrorMessage = "Password must not exceed 72 characters")]
    public string NewPassword { get; set; } = null!;
}
