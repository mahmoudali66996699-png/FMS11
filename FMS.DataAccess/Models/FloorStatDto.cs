namespace FMS.DataAccess.Models;

public class FloorStatDto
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