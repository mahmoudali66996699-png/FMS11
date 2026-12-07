using System.ComponentModel.DataAnnotations;
using FMS.BusinessLogic.DTOs.Validation;

namespace FMS.BusinessLogic.DTOs.Users;

public class AdminResetPasswordDto
{
    [Required(ErrorMessage = "A new password is required")]
    [StrongPassword]
    [MaxLength(72, ErrorMessage = "Password must not exceed 72 characters")]
    public string NewPassword { get; set; } = null!;
}
