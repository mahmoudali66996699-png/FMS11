using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Dashboard;

public class DashboardRepository : IDashboardRepository
{
    private readonly IDbContextFactory<FmsContext> _contextFactory;

    public DashboardRepository(IDbContextFactory<FmsContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<List<FloorStatDto>> GetDashboardFullAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Database
            .SqlQuery<FloorStatDto>($"EXEC usp_DashboardFull")
            .ToListAsync();
    }

    public async Task<List<EmployeeTodayDto>> GetEmployeesTodayAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Database
            .SqlQuery<EmployeeTodayDto>($"EXEC usp_EmployeesToday")
            .ToListAsync();
    }

    public async Task<TodayStatsDto?> GetTodayStatsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        var result = await context.Database
            .SqlQuery<TodayStatsDto>($"EXEC usp_TodayStats")
            .ToListAsync();

        return result.FirstOrDefault();
    }
}