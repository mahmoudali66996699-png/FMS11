namespace FMS.BusinessLogic.Services.PasswordReset;

public interface IPasswordResetTokenGenerator
{
    // URL-safe raw token sent to the user by email. Never stored as-is.
    string GenerateRawToken();

    // SHA-256 of the raw token, in the form stored in PasswordResetTokens.
    byte[] Hash(string rawToken);
}
