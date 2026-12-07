namespace FMS.BusinessLogic.DTOs.Notifications
{
    public class NotificationDto
    {
        public long Id { get; set; }
        public int? RoomId { get; set; }
        public string? RoomName { get; set; }
        public string? FloorCode { get; set; }
        public string EventType { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
    }
}
