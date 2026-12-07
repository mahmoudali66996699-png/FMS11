using System.Security.Cryptography;
using System.Text;

namespace FMS.BusinessLogic.Services.PasswordReset;

public class PasswordResetTokenGenerator : IPasswordResetTokenGenerator
{
    private const int TokenSizeInBytes = 32;

    public string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenSizeInBytes);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public byte[] Hash(string rawToken) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
}
