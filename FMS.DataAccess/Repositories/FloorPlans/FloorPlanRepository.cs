using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.FloorPlans;

public sealed class FloorPlanRepository(FmsContext context) : IFloorPlanRepository
{
    public Task<int?> GetFloorIdAsync(string floorCode, CancellationToken cancellationToken) =>
        context.Floors.Where(f => f.Code == floorCode)
            .Select(f => (int?)f.Id).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> RoomBelongsToFloorAsync(int roomId, int floorId, CancellationToken cancellationToken) =>
        context.Rooms.AnyAsync(room => room.Id == roomId && room.FloorId == floorId, cancellationToken);

    public Task<List<FloorPlanHotspot>> GetAllAsync(int floorId, CancellationToken cancellationToken) =>
        // A room moved through the existing room API must never lead to another floor from this plan.
        context.FloorPlanHotspots.AsNoTracking().Where(h => h.FloorId == floorId && h.Room.FloorId == floorId)
            .OrderBy(h => h.Id).ToListAsync(cancellationToken);

    public Task<FloorPlanHotspot?> FindAsync(int floorId, Guid id, CancellationToken cancellationToken) =>
        context.FloorPlanHotspots.FirstOrDefaultAsync(h => h.FloorId == floorId && h.Id == id, cancellationToken);

    public async Task AddAsync(FloorPlanHotspot hotspot, CancellationToken cancellationToken) =>
        await context.FloorPlanHotspots.AddAsync(hotspot, cancellationToken);

    public void Remove(FloorPlanHotspot hotspot) => context.FloorPlanHotspots.Remove(hotspot);

    public async Task SaveAsync(CancellationToken cancellationToken) =>
        await context.SaveChangesAsync(cancellationToken);
}
