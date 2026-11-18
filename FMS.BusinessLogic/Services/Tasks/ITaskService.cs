using FMS.BusinessLogic.DTOs.Tasks;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Tasks
{
    public interface ITaskService
    {
        Task<Result<List<TaskDto>>> GetAllTasksByRoomAsync(int roomId);

        Task<Result<TaskDto>> CreateTaskAsync(int roomId, CreateTaskDto dto);

        Task<Result<string>> UpdateTaskStatusAsync(int taskInstanceId, UpdateTaskStatusDto dto);

        Task<Result<string>> UpdateTaskDescriptionAsync(int roomTaskColumnId, UpdateTaskDescriptionDto dto);

        Task<Result<string>> DeleteTaskAsync(int roomTaskColumnId);
    }
}