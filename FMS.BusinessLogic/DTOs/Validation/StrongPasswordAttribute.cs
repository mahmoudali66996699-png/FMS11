using System.ComponentModel.DataAnnotations;

namespace FMS.BusinessLogic.DTOs.Validation;

// The one password rule for every way a password gets set (register, self-service reset,
// admin reset): at least 8 characters, with both letters and digits. The upper limit stays a
// separate [MaxLength(72)] because that is BCrypt's input limit, not a policy choice.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class StrongPasswordAttribute : ValidationAttribute
{
    public const int MinLength = 8;

    public StrongPasswordAttribute()
        : base("Password must be at least 8 characters and contain both letters and numbers")
    {
    }

    // A missing value is [Required]'s job to report, so it isn't reported twice.
    public override bool IsValid(object? value) =>
        value is null
        || (value is string password
            && password.Length >= MinLength
            && password.Any(char.IsLetter)
            && password.Any(char.IsDigit));
}
