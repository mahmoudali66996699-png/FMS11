using System.ComponentModel.DataAnnotations;

namespace FMS.BusinessLogic.DTOs.Auth;

public class VerifyEmailDto
{
    [Required(ErrorMessage = "Token is required")]
    public string Token { get; set; } = null!;
}
