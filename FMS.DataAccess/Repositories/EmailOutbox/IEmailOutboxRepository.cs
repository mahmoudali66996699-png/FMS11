using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.EmailOutbox;

public interface IEmailOutboxRepository : IGenericRepository<Models.EmailOutbox>
{
    // Atomically marks up to batchSize due messages as Processing and returns them,
    // using UPDLOCK/READPAST so two running instances never claim the same row.
    Task<List<Models.EmailOutbox>> ClaimPendingBatchAsync(int batchSize);
}
