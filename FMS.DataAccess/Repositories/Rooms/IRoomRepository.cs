using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Rooms
{
    public interface IRoomRepository : IGenericRepository<Room>
    {
        Task<List<FloorRoomsDto>> GetAllRoomsAsync();
        Task<Room?> GetTrackedRoomWithPhasesAsync(int roomId);
        Task<bool> RoomExistsAsync(int floorId, string name, int? excludeRoomId = null);
        Task<bool> CategoryBelongsToFloorAsync(int categoryId, int floorId);
        Task<bool> FloorExistsAsync(int floorId);
        Task<Room> CreateRoomWithPhasesAsync(Room room, List<Phase> phases);
        Task DeleteRoomWithRelatedDataAsync(Room room);
    }
}
