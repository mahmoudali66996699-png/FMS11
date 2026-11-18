using FMS.BusinessLogic.DTOs.Dashboard;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.Dashboard;

namespace FMS.BusinessLogic.Services.Dashboard;

public class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _repository;

    public DashboardService(IDashboardRepository repository)
    {
        _repository = repository;
    }

    public async Task<DashboardResponseDto> GetFullDashboardAsync()
    {
        var floorsTask = _repository.GetDashboardFullAsync();
        var employeesTask = _repository.GetEmployeesTodayAsync();
        var todayStatsTask = _repository.GetTodayStatsAsync();

        await Task.WhenAll(floorsTask, employeesTask, todayStatsTask);

        var floors = floorsTask.Result;
        var employees = employeesTask.Result;
        var todayStats = todayStatsTask.Result;

        return new DashboardResponseDto
        {
            Floors = MapFloors(floors),
            Summary = BuildSummary(floors),
            EmployeesToday = MapEmployees(employees),
            TodayStats = MapTodayStats(todayStats)
        };
    }

    private static List<FloorStatResponseDto> MapFloors(List<FloorStatDto> floors)
    {
        return floors.Select(f => new FloorStatResponseDto
        {
            FloorId = f.FloorId,
            Code = f.Code,
            TotalTasks = f.TotalTasks,
            CompletedTasks = f.CompletedTasks,
            PendingTasks = f.PendingTasks,
            TasksCompletionPct = f.TasksCompletionPct,
            TotalSystem = f.TotalSystem,
            CompletedSystem = f.CompletedSystem,
            PendingSystem = f.PendingSystem,
            RoomsCompletionPct = f.RoomsCompletionPct
        }).ToList();
    }

    private static BuildingSummaryDto BuildSummary(List<FloorStatDto> floors)
    {
        var totalTasks = floors.Sum(f => f.TotalTasks);
        var completedTasks = floors.Sum(f => f.CompletedTasks);
        var totalSystem = floors.Sum(f => f.TotalSystem);
        var completedSystem = floors.Sum(f => f.CompletedSystem);

        return new BuildingSummaryDto
        {
            TotalTasks = totalTasks,
            CompletedTasks = completedTasks,
            PendingTasks = totalTasks - completedTasks,
            TasksCompletionPct = totalTasks == 0
                ? null
                : Math.Round(completedTasks * 100.0m / totalTasks, 1),

            TotalSystem = totalSystem,
            CompletedSystem = completedSystem,
            PendingSystem = totalSystem - completedSystem,
            RoomsCompletionPct = totalSystem == 0
                ? null
                : Math.Round(completedSystem * 100.0m / totalSystem, 1)
        };
    }

    private static List<EmployeeTodayResponseDto> MapEmployees(List<EmployeeTodayDto> employees)
    {
        return employees.Select(e => new EmployeeTodayResponseDto
        {
            UserId = e.UserId,
            Username = e.Username,
            TasksCompleted = e.TasksCompleted,
            RoomsCompleted = e.RoomsCompleted
        }).ToList();
    }

    private static TodayStatsResponseDto MapTodayStats(TodayStatsDto? stats)
    {
        return new TodayStatsResponseDto
        {
            TasksCompletedToday = stats?.TasksCompletedToday ?? 0,
            RoomsWithCompletionToday = stats?.RoomsWithCompletionToday ?? 0
        };
    }
}