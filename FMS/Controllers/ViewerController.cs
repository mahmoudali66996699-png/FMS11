using FMS.BusinessLogic.DTOs.Viewer;
using FMS.BusinessLogic.Services.Viewer;
using FMS.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "ViewerOnly")]
    public class ViewerController : ControllerBase
    {
        private readonly IViewerService _viewerService;

        public ViewerController(IViewerService viewerService)
        {
            _viewerService = viewerService;
        }

        // The room comes from the token, never from the request: a viewer can only ever see the room they scanned.
        [HttpGet("room")]
        [ProducesResponseType(typeof(ViewerRoomDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetRoom()
        {
            if (!int.TryParse(User.FindFirst(AppRoles.RoomIdClaim)?.Value, out var roomId))
                return Forbid();

            var result = await _viewerService.GetRoomViewAsync(roomId);
            return result.Success ? Ok(result.Data) : NotFound(result.Message);
        }
    }
}
