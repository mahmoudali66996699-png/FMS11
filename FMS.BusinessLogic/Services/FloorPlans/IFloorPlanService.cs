using FMS.BusinessLogic.DTOs.FloorPlans;
using FMS.Common;

namespace FMS.BusinessLogic.Services.FloorPlans;

public interface IFloorPlanService
{
    Task<Result<List<HotspotResponseDto>>> GetAllAsync(string floorCode, CancellationToken cancellationToken);
    Task<Result<HotspotResponseDto>> SaveAsync(string floorCode, Guid? id, SaveHotspotDto dto, CancellationToken cancellationToken);
    Task<Result<bool>> DeleteAsync(string floorCode, Guid id, CancellationToken cancellationToken);
}
