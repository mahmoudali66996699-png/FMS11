using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using FMS.BusinessLogic.DTOs.Dashboard;
using FMS.BusinessLogic.Services.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(DashboardResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetDashboard()
    {
        var result = await _dashboardService.GetFullDashboardAsync();
        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return Forbid();
            result.EmployeesToday = result.EmployeesToday.Where(e => e.UserId == userId).ToList();
        }
        return Ok(result);
    }
}