using System.ComponentModel.DataAnnotations;

namespace FMS.BusinessLogic.DTOs.FloorPlans;

public sealed class SaveHotspotDto
{
    [Range(1, int.MaxValue)]
    public int RoomId { get; set; }

    [Required, Range(typeof(decimal), "0", "100")]
    public decimal? X { get; set; }

    [Required, Range(typeof(decimal), "0", "100")]
    public decimal? Y { get; set; }
}
