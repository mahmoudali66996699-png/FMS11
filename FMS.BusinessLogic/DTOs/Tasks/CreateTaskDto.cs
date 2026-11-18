namespace FMS.BusinessLogic.DTOs.Tasks
{
    public class CreateTaskDto
    {
        public string Description { get; set; } = null!;
        public bool ShowStatus { get; set; } = true;
        public bool ShowNote { get; set; } = true;
        public bool ShowCompleted { get; set; } = true;
        public bool ShowExecutor { get; set; } = true;
    }
}