using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.PasswordResetTokens;

public class PasswordResetTokenRepository : GenericRepository<PasswordResetToken>, IPasswordResetTokenRepository
{
    public PasswordResetTokenRepository(FmsContext context) : base(context) { }

    public async Task<PasswordResetToken?> GetByTokenHashAsync(byte[] tokenHash) =>
        await _dbSet.FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

    public async Task InvalidateActiveTokensForUserAsync(int userId)
    {
        var now = DateTime.UtcNow;
        var activeTokens = await _dbSet
            .Where(t => t.UserId == userId && t.UsedAt == null && t.ExpiresAt > now)
            .ToListAsync();

        foreach (var token in activeTokens)
            token.UsedAt = now;
    }

    public async Task<PasswordResetToken?> TryClaimAsync(byte[] tokenHash)
    {
        // Only "unused" is enforced atomically here; expiry is checked by the
        // caller (with an injectable clock) so that logic stays unit-testable.
        const string sql = """
            UPDATE TOP (1) prt
            SET used_at = SYSUTCDATETIME()
            OUTPUT INSERTED.*
            FROM dbo.PasswordResetTokens prt
            WHERE prt.token_hash = {0} AND prt.used_at IS NULL;
            """;

        // FirstOrDefaultAsync would make EF try to compose a TOP(1) onto this raw
        // SQL, which fails the same way Include did for the outbox claim: an
        // UPDATE ... OUTPUT statement isn't "composable". The SQL already limits
        // itself to one row, so a plain list read (0 or 1 rows) is enough.
        var claimed = await _dbSet.FromSqlRaw(sql, tokenHash).ToListAsync();
        return claimed.FirstOrDefault();
    }
}
