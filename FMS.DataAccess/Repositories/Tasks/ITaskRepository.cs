using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Tasks
{
    public interface ITaskRepository
    {
        Task<List<RoomTaskDto>> GetAllTasksByRoomAsync(int roomId);
        Task<TaskInstance?> GetTaskInstanceByIdAsync(int taskInstanceId);
        Task AddCompletionLogAsync(TaskCompletionLog log);
        Task VoidActiveCompletionLogAsync(int roomTaskColumnId, int? phaseRunId);

        Task<int?> GetCurrentPhaseRunIdAsync(int roomId);

        Task<RoomTaskColumn> AddTaskColumnAsync(RoomTaskColumn column);

        Task<TaskInstance> AddTaskInstanceAsync(TaskInstance instance);

        Task<RoomTaskColumn?> GetTaskColumnByIdAsync(int roomTaskColumnId);

       

        Task SaveChangesAsync();
    }
}