using System.Security.Claims;
using FMS.DataAccess.Repositories.Tasks;
using Microsoft.AspNetCore.Authorization;
using FMS.BusinessLogic.DTOs.Tasks;
using FMS.BusinessLogic.Services.Tasks;
using Microsoft.AspNetCore.Mvc;

namespace FMS.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly ITaskService _taskService;
        private readonly ITaskRepository _taskRepository;

        public TasksController(ITaskService taskService, ITaskRepository taskRepository)
        {
            _taskService = taskService;
            _taskRepository = taskRepository;
        }

        [HttpGet("{roomId}")]
        public async Task<IActionResult> GetAllTasks(int roomId)
        {
            var result = await _taskService.GetAllTasksByRoomAsync(roomId);

            if (!result.Success)
                return NotFound(result);

            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{roomId}")]
        public async Task<IActionResult> CreateTask(int roomId, [FromBody] CreateTaskDto dto)
        {
            var result = await _taskService.CreateTaskAsync(roomId, dto);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPut("instance/{taskInstanceId}/status")]
        public async Task<IActionResult> UpdateStatus(int taskInstanceId, [FromBody] UpdateTaskStatusDto dto)
        {
            if (!User.IsInRole("Admin"))
            {
                if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                    return Forbid();

                var instance = await _taskRepository.GetTaskInstanceByIdAsync(taskInstanceId);
                if (instance == null)
                    return NotFound();

                // A note edit keeps the existing executor; a status change is credited
                // to the authenticated user, never to an ID supplied by the browser.
                dto.ExecutorId = instance.Status == dto.Status ? instance.ExecutorId : userId;
            }

            var result = await _taskService.UpdateTaskStatusAsync(taskInstanceId, dto);

            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);

            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{roomTaskColumnId}/description")]
        public async Task<IActionResult> UpdateDescription(int roomTaskColumnId, [FromBody] UpdateTaskDescriptionDto dto)
        {
            var result = await _taskService.UpdateTaskDescriptionAsync(roomTaskColumnId, dto);

            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);

            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{roomTaskColumnId}")]
        public async Task<IActionResult> DeleteTask(int roomTaskColumnId)
        {
            var result = await _taskService.DeleteTaskAsync(roomTaskColumnId);

            if (!result.Success)
                return result.ErrorType == FMS.Common.ErrorType.NotFound ? NotFound(result) : BadRequest(result);

            return Ok(result);
        }
    }
}