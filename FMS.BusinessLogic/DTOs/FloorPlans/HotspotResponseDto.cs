namespace FMS.BusinessLogic.DTOs.FloorPlans;

public sealed record HotspotResponseDto(Guid Id, int RoomId, decimal X, decimal Y);
