using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.EmailVerificationTokens;

public interface IEmailVerificationTokenRepository : IGenericRepository<EmailVerificationToken>
{
    // Marks any still-usable token for this user as used, so a resend leaves at most
    // one live verification link per user.
    Task InvalidateActiveTokensForUserAsync(int userId);

    // Atomically marks the token used and returns it, but only if it is still
    // unused. A concurrent duplicate request gets null. Does not check expiry;
    // the caller must do that itself.
    Task<EmailVerificationToken?> TryClaimAsync(byte[] tokenHash);
}
