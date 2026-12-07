
namespace FMS.DataAccess.Models
{
    public class FloorRoomsDto
    {
        public int FloorId { get; set; }
        public string FloorCode { get; set; } = null!;
        public int? category_id { get; set; }
        public string? category_name { get; set; }
        public int? room_id { get; set; }
        public string? phase_type { get; set; }
        public string? room_name { get; set; }
        public string? qr_code_token { get; set; }
        public DateTime? PhaseEndsAt { get; set; }
        public bool HasIncompleteTasks { get; set; }
    }
}
