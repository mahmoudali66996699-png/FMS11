using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Tasks
{
    public class TaskRepository : ITaskRepository
    {
        private readonly FmsContext _context;

        public TaskRepository(FmsContext context)
        {
            _context = context;
        }

        public async Task<List<RoomTaskDto>> GetAllTasksByRoomAsync(int roomId)
        {
            return await _context.Database
                .SqlQuery<RoomTaskDto>($"EXEC usp_GetRoomTasksCurrentPhase {roomId}")
                .ToListAsync();
        }

        public async Task<int?> GetCurrentPhaseRunIdAsync(int roomId)
        {
            var state = await _context.RoomPhaseStates
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.RoomId == roomId);

            return state?.CurrentPhaseRunId;
        }

        public async Task<RoomTaskColumn> AddTaskColumnAsync(RoomTaskColumn column)
        {
            _context.RoomTaskColumns.Add(column);
            await _context.SaveChangesAsync();
            return column;
        }

        public async Task<TaskInstance> AddTaskInstanceAsync(TaskInstance instance)
        {
            _context.TaskInstances.Add(instance);
            await _context.SaveChangesAsync();
            return instance;
        }

        public async Task<RoomTaskColumn?> GetTaskColumnByIdAsync(int roomTaskColumnId)
        {
            return await _context.RoomTaskColumns
                .FirstOrDefaultAsync(x => x.Id == roomTaskColumnId);
        }

        public async Task<TaskInstance?> GetTaskInstanceByIdAsync(int taskInstanceId)
        {
            // لازم Include لـ RoomTaskColumn حتى نعرف RoomId لما نكتب بالـ TaskCompletionLog
            return await _context.TaskInstances
                .Include(x => x.RoomTaskColumn)
                .FirstOrDefaultAsync(x => x.Id == taskInstanceId);
        }

        public async Task AddCompletionLogAsync(TaskCompletionLog log)
        {
            _context.TaskCompletionLogs.Add(log);
            await _context.SaveChangesAsync();
        }

        public async Task VoidActiveCompletionLogAsync(int roomTaskColumnId, int? phaseRunId)
        {
            var log = await _context.TaskCompletionLogs
                .Where(x => x.RoomTaskColumnId == roomTaskColumnId
                         && x.PhaseRunId == phaseRunId
                         && x.VoidedAt == null)
                .OrderByDescending(x => x.CompletedAt)
                .FirstOrDefaultAsync();

            if (log != null)
            {
                log.VoidedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}