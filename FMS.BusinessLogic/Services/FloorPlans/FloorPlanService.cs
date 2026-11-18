using FMS.BusinessLogic.DTOs.FloorPlans;
using FMS.Common;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.FloorPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.FloorPlans;

public sealed class FloorPlanService(IFloorPlanRepository repository, ILogger<FloorPlanService> logger) : IFloorPlanService
{
    private static HotspotResponseDto Map(FloorPlanHotspot h) => new(h.Id, h.RoomId, h.X, h.Y);

    public async Task<Result<List<HotspotResponseDto>>> GetAllAsync(string floorCode, CancellationToken cancellationToken)
    {
        var floorId = await repository.GetFloorIdAsync(floorCode, cancellationToken);
        if (floorId is null) return Result<List<HotspotResponseDto>>.Fail("Floor not found.", ErrorType.NotFound);
        var hotspots = await repository.GetAllAsync(floorId.Value, cancellationToken);
        return Result<List<HotspotResponseDto>>.Ok(hotspots.Select(Map).ToList());
    }

    public async Task<Result<HotspotResponseDto>> SaveAsync(string floorCode, Guid? id, SaveHotspotDto dto, CancellationToken cancellationToken)
    {
        if (dto.RoomId <= 0 || dto.X is null or < 0 or > 100 || dto.Y is null or < 0 or > 100)
            return Result<HotspotResponseDto>.Fail("A room and coordinates between 0 and 100 are required.");

        var floorId = await repository.GetFloorIdAsync(floorCode, cancellationToken);
        if (floorId is null) return Result<HotspotResponseDto>.Fail("Floor not found.", ErrorType.NotFound);
        if (!await repository.RoomBelongsToFloorAsync(dto.RoomId, floorId.Value, cancellationToken))
            return Result<HotspotResponseDto>.Fail("The selected room does not belong to this floor.");

        var hotspot = id.HasValue ? await repository.FindAsync(floorId.Value, id.Value, cancellationToken) : null;
        if (id.HasValue && hotspot is null) return Result<HotspotResponseDto>.Fail("Hotspot not found.", ErrorType.NotFound);
        hotspot ??= new FloorPlanHotspot { Id = Guid.NewGuid(), FloorId = floorId.Value };
        hotspot.RoomId = dto.RoomId;
        hotspot.X = decimal.Round(dto.X.Value, 4);
        hotspot.Y = decimal.Round(dto.Y.Value, 4);
        if (!id.HasValue) await repository.AddAsync(hotspot, cancellationToken);
        try
        {
            await repository.SaveAsync(cancellationToken);
            return Result<HotspotResponseDto>.Ok(Map(hotspot));
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Concurrency conflict saving hotspot {HotspotId} on floor {FloorCode}.", id, floorCode);
            return Result<HotspotResponseDto>.Fail("This hotspot changed or was deleted. Refresh the plan and try again.", ErrorType.Conflict);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Failed to save hotspot {HotspotId} on floor {FloorCode}.", id, floorCode);
            return Result<HotspotResponseDto>.Fail("The room changed or was deleted. Refresh the plan and select a room in this floor.", ErrorType.Conflict);
        }
    }

    public async Task<Result<bool>> DeleteAsync(string floorCode, Guid id, CancellationToken cancellationToken)
    {
        var floorId = await repository.GetFloorIdAsync(floorCode, cancellationToken);
        if (floorId is null) return Result<bool>.Fail("Floor not found.", ErrorType.NotFound);
        var hotspot = await repository.FindAsync(floorId.Value, id, cancellationToken);
        if (hotspot is null) return Result<bool>.Fail("Hotspot not found.", ErrorType.NotFound);
        repository.Remove(hotspot);
        try { await repository.SaveAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Concurrency conflict deleting hotspot {HotspotId} on floor {FloorCode}.", id, floorCode);
            return Result<bool>.Fail("Hotspot not found.", ErrorType.NotFound);
        }
        return Result<bool>.Ok(true);
    }
}
