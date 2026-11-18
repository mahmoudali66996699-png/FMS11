namespace FMS.BusinessLogic.DTOs.Rooms
{
    public class UpdateRoomDto
    {
        public string Name { get; set; } = null!;
        public int FloorId { get; set; }
        public int CategoryId { get; set; }
    }
}