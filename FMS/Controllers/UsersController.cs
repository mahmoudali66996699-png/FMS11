using FMS.BusinessLogic.DTOs.Users;
using FMS.BusinessLogic.Services.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")] // adjust the role string if your Role values differ
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _userService.GetAllAsync();
        return Ok(result);
    }

    [HttpGet("pending")]
    public async Task<IActionResult> GetPending()
    {
        var result = await _userService.GetPendingApprovalAsync();
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _userService.GetByIdAsync(id);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _userService.ApproveAsync(id);
        if (result.Success) return Ok(result);
        return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id)
    {
        var result = await _userService.RejectAsync(id);
        if (result.Success) return Ok(result);
        return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        var result = await _userService.ActivateAsync(id);
        if (result.Success) return Ok(result);
        return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var result = await _userService.DeactivateAsync(id);
        if (result.Success) return Ok(result);
        return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
    }

    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] AdminResetPasswordDto dto)
    {
        var result = await _userService.ResetPasswordAsync(id, dto);
        if (result.Success) return Ok(result);
        return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
    }
}