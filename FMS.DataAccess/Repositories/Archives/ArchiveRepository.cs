using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Archives;

public sealed class ArchiveRepository(FmsContext context) : IArchiveRepository
{
    public async Task<List<ArchiveSnapshot>> GetAsync(CancellationToken cancellationToken)
    {
        return await context.ArchiveSnapshots.AsNoTracking()
            .Include(a => a.Room).ThenInclude(r => r.Floor)
            .Include(a => a.PhaseRun)
            .Include(a => a.ArchiveTaskSnapshots).ThenInclude(t => t.Executor)
            .AsSplitQuery()
            .OrderBy(a => a.Room.Floor.DisplayOrder).ThenBy(a => a.Room.Name)
            .ToListAsync(cancellationToken);
    }
}
