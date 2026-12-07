namespace FMS.BusinessLogic.DTOs.Viewer
{
    // Same information the normal room page shows, read-only. No ids of accounts, nothing editable.
    public class ViewerTaskDto
    {
        public int RoomTaskColumnId { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = null!;
        public DateTime? CompletedAt { get; set; }
        public string? Note { get; set; }
        public string? ExecutorName { get; set; }
    }

    public class ViewerRoomDto
    {
        public int RoomId { get; set; }
        public string RoomName { get; set; } = null!;
        public string FloorCode { get; set; } = null!;
        public string? QrCodeToken { get; set; }
        public string? PhaseName { get; set; }
        public string? PhaseType { get; set; }
        public DateTime? PhaseEndsAt { get; set; }
        public int TotalTasks { get; set; }
        public int DoneTasks { get; set; }
        public List<ViewerTaskDto> Tasks { get; set; } = new();
    }
}
