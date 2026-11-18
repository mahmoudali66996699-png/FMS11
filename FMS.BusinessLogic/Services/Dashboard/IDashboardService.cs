using FMS.BusinessLogic.DTOs.Dashboard;

namespace FMS.BusinessLogic.Services.Dashboard;

public interface IDashboardService
{
    Task<DashboardResponseDto> GetFullDashboardAsync();
}