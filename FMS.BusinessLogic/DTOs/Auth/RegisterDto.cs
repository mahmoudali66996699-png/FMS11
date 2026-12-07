using System.ComponentModel.DataAnnotations;
using FMS.BusinessLogic.DTOs.Validation;

namespace FMS.BusinessLogic.DTOs.Auth;

public class RegisterDto
{
    [Required(ErrorMessage = "Username is required")]
    [MinLength(3, ErrorMessage = "Username must be at least 3 characters")]
    [MaxLength(50, ErrorMessage = "Username must not exceed 50 characters")]
    public string Username { get; set; } = null!;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [MaxLength(254, ErrorMessage = "Email must not exceed 254 characters")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Password is required")]
    [StrongPassword]
    [MaxLength(72, ErrorMessage = "Password must not exceed 72 characters")]
    public string Password { get; set; } = null!;
}
