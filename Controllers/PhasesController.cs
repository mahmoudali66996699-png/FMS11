using Microsoft.AspNetCore.Authorization;
using FMS.BusinessLogic.DTOs.Phase;
using FMS.BusinessLogic.Services.Phases;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers
{
    [ApiController]
    [Route("api/rooms/{roomId}/phases")]
    [Authorize(Roles = "Admin")]
    public class PhasesController : ControllerBase
    {
        private readonly IPhaseService _phaseService;

        public PhasesController(IPhaseService phaseService)
        {
            _phaseService = phaseService;
        }

        // POST /api/rooms/{roomId}/phases
        [HttpPost]
        [ProducesResponseType(typeof(PhaseResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AddPhase(int roomId, [FromBody] CreatePhaseDto dto)
        {
            var result = await _phaseService.AddPhaseAsync(roomId, dto);
            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        // PUT /api/rooms/{roomId}/phases/{phaseId}
        [HttpPut("{phaseId}")]
        [ProducesResponseType(typeof(PhaseResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdatePhase(int roomId, int phaseId, [FromBody] UpdatePhaseDto dto)
        {
            var result = await _phaseService.UpdatePhaseAsync(phaseId, dto);
            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound
                    ? NotFound(result.Message)
                    : BadRequest(result.Message);

            return Ok(result.Data);
        }

        // DELETE /api/rooms/{roomId}/phases/{phaseId}
        [HttpDelete("{phaseId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeletePhase(int roomId, int phaseId)
        {
            var result = await _phaseService.DeletePhaseAsync(phaseId);
            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound
                    ? NotFound(result.Message)
                    : BadRequest(result.Message);

            return NoContent();
        }
    }
}