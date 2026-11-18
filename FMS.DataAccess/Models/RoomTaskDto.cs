using System;

namespace FMS.DataAccess.Models
{
    public class RoomTaskDto
    {
        public int RoomTaskColumnId { get; set; }
        public int? TaskInstanceId { get; set; }
        public int RoomId { get; set; }
        public string? Description { get; set; }
        public string Status { get; set; } = null!;
        public DateTime? CompletedAt { get; set; }
        public string? Note { get; set; }
        public int? ExecutorId { get; set; }
        public string? ExecutorName { get; set; }
    }
}