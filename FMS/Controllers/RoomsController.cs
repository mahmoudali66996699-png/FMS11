using Microsoft.AspNetCore.Authorization;
using FMS.BusinessLogic.DTOs.Rooms;
using FMS.BusinessLogic.DTOs.RoomsResponse;
using FMS.BusinessLogic.Services.Rooms;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RoomsController : ControllerBase
    {
        private readonly IRoomService _roomService;

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(List<RoomList>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<RoomList>>> GetAllRooms()
        {
            var result = await _roomService.GetAllRoomsAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        [ProducesResponseType(typeof(RoomResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetRoomById(int id)
        {
            var result = await _roomService.GetRoomByIdAsync(id);
            if (!result.Success)
                return NotFound(result.Message);

            return Ok(result.Data);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ProducesResponseType(typeof(RoomResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateRoom([FromBody] CreateRoomDto dto)
        {
            var result = await _roomService.CreateRoomAsync(dto);
            if (!result.Success)
                return BadRequest(result.Message);

            return CreatedAtAction(nameof(GetRoomById), new { id = result.Data!.Id }, result.Data);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(RoomResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateRoom(int id, [FromBody] UpdateRoomDto dto)
        {
            var result = await _roomService.UpdateRoomAsync(id, dto);
            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound
                    ? NotFound(result.Message)
                    : BadRequest(result.Message);

            return Ok(result.Data);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{id}/copy")]
        [ProducesResponseType(typeof(RoomResponseDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CopyRoom(int id)
        {
            var result = await _roomService.CopyRoomAsync(id);
            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound
                    ? NotFound(result.Message)
                    : BadRequest(result.Message);

            return CreatedAtAction(nameof(GetRoomById), new { id = result.Data!.Id }, result.Data);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteRoom(int id)
        {
            var result = await _roomService.DeleteRoomAsync(id);
            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound
                    ? NotFound(result.Message)
                    : BadRequest(result.Message);

            return NoContent();
        }
    }
}