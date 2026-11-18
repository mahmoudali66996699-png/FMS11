using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Rooms
{
    public class RoomRepository : GenericRepository<Room>, IRoomRepository
    {
        public RoomRepository(FmsContext context) : base(context) { }

        public async Task<List<FloorRoomsDto>> GetAllRoomsAsync()
        {
            return await _context.Database
                .SqlQuery<FloorRoomsDto>($"EXEC usp_GetFloorsWithRooms")
                .ToListAsync();
        }

        public async Task<Room?> GetTrackedRoomWithPhasesAsync(int roomId)
        {
            return await _context.Rooms
                .Include(r => r.Phases)
                .FirstOrDefaultAsync(r => r.Id == roomId);
        }

        public async Task<bool> RoomExistsAsync(int floorId, string name, int? excludeRoomId = null)
        {
            return await _context.Rooms.AnyAsync(r =>
                r.FloorId == floorId &&
                r.Name == name &&
                (excludeRoomId == null || r.Id != excludeRoomId));
        }

        public Task<bool> CategoryBelongsToFloorAsync(int categoryId, int floorId) =>
            _context.RoomCategories.AnyAsync(c => c.Id == categoryId && c.FloorId == floorId);

        public Task<bool> FloorExistsAsync(int floorId) =>
            _context.Floors.AnyAsync(f => f.Id == floorId);

        public async Task DeleteRoomWithRelatedDataAsync(Room room)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // These records restrict deletion instead of cascading with the room.
                await _context.TaskCompletionLogs
                    .Where(log => log.RoomId == room.Id)
                    .ExecuteDeleteAsync();

                // Include notifications linked through a phase run, even when RoomId is null.
                // Their email outbox and user notification records already cascade.
                await _context.NotificationEvents
                    .Where(notification => notification.RoomId == room.Id ||
                        (notification.PhaseRunId != null && _context.PhaseRuns.Any(run =>
                            run.Id == notification.PhaseRunId && run.RoomId == room.Id)))
                    .ExecuteDeleteAsync();

                // Existing database cascades remove phases, runs, tasks, task instances,
                // room phase state, archive snapshots and archived task snapshots.
                Delete(room);
                await SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<Room> CreateRoomWithPhasesAsync(Room room, List<Phase> phases)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                await AddAsync(room);
                await SaveChangesAsync();

                foreach (var phase in phases)
                    phase.RoomId = room.Id;

                await _context.Phases.AddRangeAsync(phases);
                await SaveChangesAsync();

                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC usp_BootstrapRoom @p0", room.Id);

                await transaction.CommitAsync();
                return room;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
