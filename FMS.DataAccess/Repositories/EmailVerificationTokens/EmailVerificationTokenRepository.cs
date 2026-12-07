using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.EmailVerificationTokens;

public class EmailVerificationTokenRepository : GenericRepository<EmailVerificationToken>, IEmailVerificationTokenRepository
{
    public EmailVerificationTokenRepository(FmsContext context) : base(context) { }

    public async Task InvalidateActiveTokensForUserAsync(int userId)
    {
        var now = DateTime.UtcNow;
        var activeTokens = await _dbSet
            .Where(t => t.UserId == userId && t.UsedAt == null && t.ExpiresAt > now)
            .ToListAsync();

        foreach (var token in activeTokens)
            token.UsedAt = now;
    }

    public async Task<EmailVerificationToken?> TryClaimAsync(byte[] tokenHash)
    {
        // Same claim-by-UPDATE as password reset tokens: only "unused" is enforced
        // atomically here, expiry is checked by the caller with an injectable clock.
        // The raw SQL is not composable, so it is read as a list instead of
        // FirstOrDefaultAsync (the SQL already limits itself to one row).
        const string sql = """
            UPDATE TOP (1) evt
            SET used_at = SYSUTCDATETIME()
            OUTPUT INSERTED.*
            FROM dbo.EmailVerificationTokens evt
            WHERE evt.token_hash = {0} AND evt.used_at IS NULL;
            """;

        var claimed = await _dbSet.FromSqlRaw(sql, tokenHash).ToListAsync();
        return claimed.FirstOrDefault();
    }
}
