using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Dashboard;

public interface IDashboardRepository
{
  
    Task<List<FloorStatDto>> GetDashboardFullAsync();
    Task<List<EmployeeTodayDto>> GetEmployeesTodayAsync();
    Task<TodayStatsDto?> GetTodayStatsAsync();
}