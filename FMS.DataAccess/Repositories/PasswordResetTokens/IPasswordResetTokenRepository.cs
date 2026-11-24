using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.PasswordResetTokens;

public interface IPasswordResetTokenRepository : IGenericRepository<PasswordResetToken>
{
    Task<PasswordResetToken?> GetByTokenHashAsync(byte[] tokenHash);

    // Marks any still-usable token for this user as used, so a new request
    // leaves at most one live token per user.
    Task InvalidateActiveTokensForUserAsync(int userId);

    // Atomically marks the token used and returns it, but only if it is still
    // unused. A concurrent duplicate request gets null. Does not check expiry;
    // the caller must do that itself.
    Task<PasswordResetToken?> TryClaimAsync(byte[] tokenHash);
}
