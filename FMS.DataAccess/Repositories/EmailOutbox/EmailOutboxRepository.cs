using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.EmailOutbox;

public class EmailOutboxRepository : GenericRepository<Models.EmailOutbox>, IEmailOutboxRepository
{
    public EmailOutboxRepository(FmsContext context) : base(context) { }

    public async Task<List<Models.EmailOutbox>> ClaimPendingBatchAsync(int batchSize)
    {
        const string sql = """
            UPDATE TOP ({0}) eo
            SET status = N'Processing', last_attempted_at = SYSUTCDATETIME()
            OUTPUT INSERTED.*
            FROM dbo.EmailOutbox eo WITH (UPDLOCK, READPAST)
            WHERE eo.status = N'Pending' AND eo.next_attempt_at <= SYSUTCDATETIME();
            """;

        // An UPDATE ... OUTPUT statement is not "composable" SQL, so EF Core can't
        // attach an Include (a JOIN) directly onto it. Claim first, then re-read
        // the same (now Processing) rows with RecipientUser via an ordinary query.
        var claimed = await _dbSet.FromSqlRaw(sql, batchSize).ToListAsync();
        if (claimed.Count == 0)
            return claimed;

        var claimedIds = claimed.Select(m => m.Id).ToList();
        return await _dbSet
            .Include(e => e.RecipientUser)
            .Where(e => claimedIds.Contains(e.Id))
            .ToListAsync();
    }
}
