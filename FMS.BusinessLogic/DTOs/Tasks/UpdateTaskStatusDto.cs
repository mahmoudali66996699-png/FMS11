namespace FMS.BusinessLogic.DTOs.Tasks
{
    public class UpdateTaskStatusDto
    {
        public string Status { get; set; } = null!; // "Done" or "Pending"
        public string? Note { get; set; }
        public int? ExecutorId { get; set; }
    }
}