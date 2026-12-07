using System.ComponentModel.DataAnnotations;
using FMS.BusinessLogic.DTOs.Validation;

namespace FMS.BusinessLogic.DTOs.Auth;

public class ResetPasswordDto
{
    [Required(ErrorMessage = "Token is required")]
    public string Token { get; set; } = null!;

    [Required(ErrorMessage = "A new password is required")]
    [StrongPassword]
    [MaxLength(72, ErrorMessage = "Password must not exceed 72 characters")]
    public string NewPassword { get; set; } = null!;
}
