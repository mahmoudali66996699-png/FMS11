namespace FMS.BusinessLogic.DTOs.Dashboard
{

    public class FloorStatResponseDto
    {
        public int FloorId { get; set; }
        public string Code { get; set; } = null!;
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int PendingTasks { get; set; }
        public decimal? TasksCompletionPct { get; set; }
        public int TotalSystem { get; set; }
        public int CompletedSystem { get; set; }
        public int PendingSystem { get; set; }
        public decimal? RoomsCompletionPct { get; set; }
    }

    public class BuildingSummaryDto
    {
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int PendingTasks { get; set; }
        public decimal? TasksCompletionPct { get; set; }
        public int TotalSystem { get; set; }
        public int CompletedSystem { get; set; }
        public int PendingSystem { get; set; }
        public decimal? RoomsCompletionPct { get; set; }
    }

    public class EmployeeTodayResponseDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = null!;
        public int TasksCompleted { get; set; }
        public int RoomsCompleted { get; set; }
    }

    public class TodayStatsResponseDto
    {
        public int TasksCompletedToday { get; set; }
        public int RoomsWithCompletionToday { get; set; }
    }

    public class DashboardResponseDto
    {
        public List<FloorStatResponseDto> Floors { get; set; } = new();
        public BuildingSummaryDto Summary { get; set; } = new();
        public List<EmployeeTodayResponseDto> EmployeesToday { get; set; } = new();
        public TodayStatsResponseDto TodayStats { get; set; } = new();
    }
}