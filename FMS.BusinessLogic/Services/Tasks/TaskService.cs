using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.Tasks;
using FMS.BusinessLogic.DTOs.Tasks;
using FMS.Common;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Tasks
{
    public class TaskService : ITaskService
    {
        private readonly ITaskRepository _taskRepository;
        private readonly ILogger<TaskService> _logger;

        private static readonly string[] AllowedStatuses = { "Pending", "Done" };

        public TaskService(ITaskRepository taskRepository, ILogger<TaskService> logger)
        {
            _taskRepository = taskRepository;
            _logger = logger;
        }

        public async Task<Result<List<TaskDto>>> GetAllTasksByRoomAsync(int roomId)
        {
            if (roomId <= 0)
                return Result<List<TaskDto>>.Fail("Invalid room ID.");

            var dbResult = await _taskRepository.GetAllTasksByRoomAsync(roomId);

            if (dbResult == null || dbResult.Count == 0)
                return Result<List<TaskDto>>.Fail("No tasks found for this room.");

            var tasks = dbResult.Select(x => new TaskDto
            {
                RoomTaskColumnId = x.RoomTaskColumnId,
                TaskInstanceId = x.TaskInstanceId,
                RoomId = x.RoomId,
                Description = x.Description,
                Status = x.Status,
                CompletedAt = x.CompletedAt.HasValue ? DateTime.SpecifyKind(x.CompletedAt.Value, DateTimeKind.Utc) : null,
                Note = x.Note,
                ExecutorId = x.ExecutorId,
                ExecutorName = x.ExecutorName
            }).ToList();

            return Result<List<TaskDto>>.Ok(tasks);
        }

        public async Task<Result<TaskDto>> CreateTaskAsync(int roomId, CreateTaskDto dto)
        {
            if (roomId <= 0)
                return Result<TaskDto>.Fail("Invalid room ID.");

            if (dto == null)
                return Result<TaskDto>.Fail("Task data is missing.");

            if (string.IsNullOrWhiteSpace(dto.Description))
                return Result<TaskDto>.Fail("Task description is required.");

            if (dto.Description.Length > 500)
                return Result<TaskDto>.Fail("Task description is too long (max 500 characters).");

            try
            {
                var column = new RoomTaskColumn
                {
                    RoomId = roomId,
                    Description = dto.Description.Trim(),
                    DisplayOrder = 0,
                    IsActive = true,
                    ShowStatus = dto.ShowStatus,
                    ShowNote = dto.ShowNote,
                    ShowCompleted = dto.ShowCompleted,
                    ShowExecutor = dto.ShowExecutor
                };

                await _taskRepository.AddTaskColumnAsync(column);

                var currentPhaseRunId = await _taskRepository.GetCurrentPhaseRunIdAsync(roomId);

                TaskInstance? instance = null;

                if (currentPhaseRunId.HasValue)
                {
                    instance = new TaskInstance
                    {
                        RoomTaskColumnId = column.Id,
                        PhaseRunId = currentPhaseRunId.Value,
                        Status = "Pending"
                    };

                    await _taskRepository.AddTaskInstanceAsync(instance);
                }

                var result = new TaskDto
                {
                    RoomTaskColumnId = column.Id,
                    TaskInstanceId = instance?.Id,
                    RoomId = roomId,
                    Description = column.Description,
                    Status = instance?.Status ?? "Pending",
                    CompletedAt = instance?.CompletedAt,
                    Note = instance?.Note
                };

                var message = currentPhaseRunId.HasValue
                    ? "Task created successfully."
                    : "Task created, but there is no active phase for this room, so it won't appear in the current task list.";

                return Result<TaskDto>.Ok(result, message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create a task for room {RoomId}.", roomId);
                return Result<TaskDto>.Fail("Failed to create the task. Make sure the room exists.", ErrorType.Unexpected);
            }
        }

        public async Task<Result<string>> UpdateTaskStatusAsync(int taskInstanceId, UpdateTaskStatusDto dto)
        {
            if (taskInstanceId <= 0)
                return Result<string>.Fail("Invalid task instance ID.");

            if (dto == null)
                return Result<string>.Fail("Update data is missing.");

            if (string.IsNullOrWhiteSpace(dto.Status))
                return Result<string>.Fail("Task status is required.");

            if (!AllowedStatuses.Contains(dto.Status))
                return Result<string>.Fail($"Invalid status. Allowed values: {string.Join(", ", AllowedStatuses)}.");

            if (dto.Note != null && dto.Note.Length > 1000)
                return Result<string>.Fail("Note is too long (max 1000 characters).");

            var instance = await _taskRepository.GetTaskInstanceByIdAsync(taskInstanceId);

            if (instance == null)
                return Result<string>.Fail("This task instance was not found. It may have been deleted, or the active phase changed.", ErrorType.NotFound);

            try
            {
                var wasDone = instance.Status == "Done";
                var willBeDone = dto.Status == "Done";

                instance.Status = dto.Status;
                instance.Note = dto.Note;
                instance.ExecutorId = dto.ExecutorId;
                instance.CompletedAt = willBeDone ? (wasDone ? instance.CompletedAt : DateTime.UtcNow) : null;

                await _taskRepository.SaveChangesAsync();

                // سجل التقارير اليومية (TaskCompletionLog) منفصل عن TaskInstance، لازم يتحدث يدوياً هون
                if (willBeDone && !wasDone)
                {
                    await _taskRepository.AddCompletionLogAsync(new TaskCompletionLog
                    {
                        RoomTaskColumnId = instance.RoomTaskColumnId,
                        RoomId = instance.RoomTaskColumn.RoomId,
                        PhaseRunId = instance.PhaseRunId,
                        ExecutorId = dto.ExecutorId,
                        CompletedAt = instance.CompletedAt!.Value
                    });
                }
                else if (!willBeDone && wasDone)
                {
                    await _taskRepository.VoidActiveCompletionLogAsync(instance.RoomTaskColumnId, instance.PhaseRunId);
                }

                return Result<string>.Ok(dto.Status, "Task status updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update task instance {TaskInstanceId}.", taskInstanceId);
                return Result<string>.Fail("Failed to update task status.", ErrorType.Unexpected);
            }
        }

        public async Task<Result<string>> UpdateTaskDescriptionAsync(int roomTaskColumnId, UpdateTaskDescriptionDto dto)
        {
            if (roomTaskColumnId <= 0)
                return Result<string>.Fail("Invalid task ID.");

            if (dto == null || string.IsNullOrWhiteSpace(dto.Description))
                return Result<string>.Fail("Task description is required.");

            if (dto.Description.Length > 500)
                return Result<string>.Fail("Task description is too long (max 500 characters).");

            var column = await _taskRepository.GetTaskColumnByIdAsync(roomTaskColumnId);

            if (column == null)
                return Result<string>.Fail("This task was not found.", ErrorType.NotFound);

            if (!column.IsActive)
                return Result<string>.Fail("Cannot edit a deleted task.");

            try
            {
                column.Description = dto.Description.Trim();
                await _taskRepository.SaveChangesAsync();

                return Result<string>.Ok(column.Description, "Task description updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update description for task column {RoomTaskColumnId}.", roomTaskColumnId);
                return Result<string>.Fail("Failed to update task description.", ErrorType.Unexpected);
            }
        }

        public async Task<Result<string>> DeleteTaskAsync(int roomTaskColumnId)
        {
            if (roomTaskColumnId <= 0)
                return Result<string>.Fail("Invalid task ID.");

            var column = await _taskRepository.GetTaskColumnByIdAsync(roomTaskColumnId);

            if (column == null)
                return Result<string>.Fail("This task was not found.", ErrorType.NotFound);

            if (!column.IsActive)
                return Result<string>.Fail("This task is already deleted.");

            try
            {
                column.IsActive = false;
                await _taskRepository.SaveChangesAsync();

                return Result<string>.Ok(string.Empty, "Task deleted successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete task column {RoomTaskColumnId}.", roomTaskColumnId);
                return Result<string>.Fail("Failed to delete the task.", ErrorType.Unexpected);
            }
        }
    }
}