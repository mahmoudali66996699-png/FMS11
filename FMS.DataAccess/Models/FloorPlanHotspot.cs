namespace FMS.DataAccess.Models;

public sealed class FloorPlanHotspot
{
    public Guid Id { get; set; }
    public int FloorId { get; set; }
    public int RoomId { get; set; }
    public decimal X { get; set; }
    public decimal Y { get; set; }
    public Room Room { get; set; } = null!;
}
