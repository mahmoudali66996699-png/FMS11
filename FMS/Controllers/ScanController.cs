using FMS.BusinessLogic.DTOs.Scan;
using FMS.BusinessLogic.Services.Scan;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [AllowAnonymous]
    [EnableRateLimiting("scan")]
    public class ScanController : ControllerBase
    {
        private readonly IScanService _scanService;

        public ScanController(IScanService scanService)
        {
            _scanService = scanService;
        }

        [HttpGet("{token}")]
        [ProducesResponseType(typeof(ScanRoomDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetRoom(string token)
        {
            var result = await _scanService.GetRoomAsync(token);
            return result.Success ? Ok(result.Data) : NotFound(result.Message);
        }

        [HttpPost("{token}/viewer")]
        [ProducesResponseType(typeof(ViewerSessionDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> StartViewerSession(string token)
        {
            var result = await _scanService.CreateViewerSessionAsync(token);
            return result.Success ? Ok(result.Data) : NotFound(result.Message);
        }
    }
}
