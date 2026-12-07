namespace FMS.BusinessLogic.DTOs.RoomsResponse
{
    public class RoomList
    {
        public int Id { get; set; }
        public string FloorCode { get; set; } = null!;
        public List<CategoryInfoDto> Categories { get; set; } = new();
    }

    public class CategoryInfoDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public List<RoomInfoDto> Rooms { get; set; } = new();
    }

    public class RoomInfoDto
    {
        public int Id { get; set; }
        public string? PhaseType { get; set; }
        public string Name { get; set; } = null!;
        public string? QrCodeToken { get; set; }
        public DateTime? PhaseEndsAt { get; set; }
        public bool HasIncompleteTasks { get; set; }
    }
}