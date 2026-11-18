using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Archives;

public interface IArchiveRepository
{
    Task<List<ArchiveSnapshot>> GetAsync(CancellationToken cancellationToken);
}
