using FMS.BusinessLogic.DTOs.FloorPlans;
using FMS.BusinessLogic.Services.FloorPlans;
using FMS.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers;

[ApiController]
[Authorize]
[Route("api/floor-plans/{floorCode}/hotspots")]
public sealed class FloorPlansController(IFloorPlanService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(string floorCode, CancellationToken cancellationToken)
    {
        var result = await service.GetAllAsync(floorCode, cancellationToken);
        return result.Success ? Ok(result.Data) : NotFound(result.Message);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(string floorCode, SaveHotspotDto dto, CancellationToken cancellationToken)
    {
        var result = await service.SaveAsync(floorCode, null, dto, cancellationToken);
        if (!result.Success) return Failure(result.Message, result.ErrorType);
        return CreatedAtAction(nameof(GetAll), new { floorCode }, result.Data);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(string floorCode, Guid id, SaveHotspotDto dto, CancellationToken cancellationToken)
    {
        var result = await service.SaveAsync(floorCode, id, dto, cancellationToken);
        return result.Success ? Ok(result.Data) : Failure(result.Message, result.ErrorType);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string floorCode, Guid id, CancellationToken cancellationToken)
    {
        var result = await service.DeleteAsync(floorCode, id, cancellationToken);
        return result.Success ? NoContent() : Failure(result.Message, result.ErrorType);
    }

    private IActionResult Failure(string message, ErrorType errorType) => errorType == ErrorType.NotFound
        ? NotFound(message) : BadRequest(message);
}
