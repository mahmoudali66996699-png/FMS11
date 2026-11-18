using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.FloorPlans;

public interface IFloorPlanRepository
{
    Task<int?> GetFloorIdAsync(string floorCode, CancellationToken cancellationToken);
    Task<bool> RoomBelongsToFloorAsync(int roomId, int floorId, CancellationToken cancellationToken);
    Task<List<FloorPlanHotspot>> GetAllAsync(int floorId, CancellationToken cancellationToken);
    Task<FloorPlanHotspot?> FindAsync(int floorId, Guid id, CancellationToken cancellationToken);
    Task AddAsync(FloorPlanHotspot hotspot, CancellationToken cancellationToken);
    void Remove(FloorPlanHotspot hotspot);
    Task SaveAsync(CancellationToken cancellationToken);
}
