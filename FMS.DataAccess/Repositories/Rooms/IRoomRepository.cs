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
        Task<Room?> GetByQrTokenWithFloorAsync(string qrCodeToken);
        Task<Room?> GetByIdWithFloorAsync(int roomId);
        Task<RoomPhaseSummary?> GetPhaseSummaryAsync(int roomId);
        Task<List<RoomTaskColumn>> GetActiveTaskColumnsAsync(int roomId);
        Task<Room> CreateRoomCopyAsync(Room room, List<Phase> phases, List<RoomTaskColumn> taskColumns);
    }
}
