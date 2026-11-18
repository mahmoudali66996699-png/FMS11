namespace FMS.DataAccess.Models;

public class EmployeeTodayDto
{
    public int UserId { get; set; }
    public string Username { get; set; } = null!;
    public int TasksCompleted { get; set; }
    public int RoomsCompleted { get; set; }
}