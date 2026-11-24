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

        return await _dbSet
            .FromSqlRaw(sql, batchSize)
            .Include(e => e.RecipientUser)
            .ToListAsync();
    }
}
