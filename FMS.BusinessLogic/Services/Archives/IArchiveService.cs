using FMS.BusinessLogic.DTOs.Archives;

namespace FMS.BusinessLogic.Services.Archives;

public interface IArchiveService
{
    Task<IEnumerable<ArchiveResponseDto>> GetAsync(CancellationToken cancellationToken);
}
