using System.Security.Claims;
using FMS.BusinessLogic.DTOs.Profiles;
using FMS.BusinessLogic.Services.Profiles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProfilesController : ControllerBase
{
    private readonly IProfileService _profileService;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxImageSizeBytes = 2 * 1024 * 1024; // 2 MB

    public ProfilesController(IProfileService profileService, IWebHostEnvironment env)
    {
        _profileService = profileService;
        _env = env;
    }

    // NOTE: assumes the JWT contains a NameIdentifier claim holding the User.Id.
    // Adjust the claim type here if ITokenService issues it under a different name.
    private int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("me")]
    [ProducesResponseType(typeof(FMS.Common.Result<ProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyProfile()
    {
        var result = await _profileService.GetByUserIdAsync(CurrentUserId);
        return result.Success ? Ok(result) : NotFound(result);
    }

    [HttpPut("me")]
    [ProducesResponseType(typeof(FMS.Common.Result<ProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FMS.Common.Result<ProfileDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateMyProfile(UpdateProfileDto dto)
    {
        var result = await _profileService.UpdateAsync(CurrentUserId, dto);
        if (result.Success) return Ok(result);
        return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
    }

    [HttpPost("me/image")]
    [ProducesResponseType(typeof(FMS.Common.Result<ProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FMS.Common.Result<ProfileDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadMyImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(FMS.Common.Result<ProfileDto>.Fail("No file was uploaded"));

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return BadRequest(FMS.Common.Result<ProfileDto>.Fail("Only .jpg, .jpeg, .png or .webp images are allowed"));

        if (file.Length > MaxImageSizeBytes)
            return BadRequest(FMS.Common.Result<ProfileDto>.Fail("Image must not exceed 2 MB"));

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var uploadsFolder = Path.Combine(webRoot, "uploads", "profiles");
        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(uploadsFolder, fileName);

        using (var stream = new FileStream(fullPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var relativePath = $"/uploads/profiles/{fileName}";
        var result = await _profileService.UpdateImageAsync(CurrentUserId, relativePath);

        if (!result.Success)
        {
            // Roll back the saved file if the DB update failed.
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
            return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
        }

        return Ok(result);
    }

    [HttpDelete("me/image")]
    [ProducesResponseType(typeof(FMS.Common.Result<ProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(FMS.Common.Result<ProfileDto>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DeleteMyImage()
    {
        var result = await _profileService.DeleteImageAsync(CurrentUserId);
        if (result.Success) return Ok(result);
        return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);
    }
}
