using FMS.BusinessLogic.Services.Staff;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public sealed class StaffController(IStaffService service) : ControllerBase
{
    [HttpGet("monthly")]
    public async Task<IActionResult> Monthly(CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.GetMonthlyAsync(cancellationToken);
            return Ok(result);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Navigation, refresh, or a replacement fetch can abort this request.
            // Treat only request cancellation as expected; other failures still propagate.
            return new EmptyResult();
        }
    }
}
