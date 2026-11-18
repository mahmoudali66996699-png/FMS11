namespace FMS.BusinessLogic.DTOs.Tasks
{
    public class TaskDto
    {
        public int RoomTaskColumnId { get; set; }
        public int? TaskInstanceId { get; set; }
        public int RoomId { get; set; }
        public string? Description { get; set; }
        public string Status { get; set; }
        public DateTime? CompletedAt { get; set; }
        public string? Note { get; set; }
        public int? ExecutorId { get; set; }
        public string? ExecutorName { get; set; }
    }
}