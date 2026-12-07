using FMS.BusinessLogic.DTOs.Rooms;
using FMS.BusinessLogic.DTOs.RoomsResponse;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Rooms
{
    public interface IRoomService
    {
        Task<List<RoomList>> GetAllRoomsAsync();
        Task<Result<RoomResponseDto>> GetRoomByIdAsync(int id);
        Task<Result<RoomResponseDto>> CreateRoomAsync(CreateRoomDto dto);
        Task<Result<RoomResponseDto>> UpdateRoomAsync(int id, UpdateRoomDto dto);
        Task<Result<string>> DeleteRoomAsync(int id);
        Task<Result<RoomResponseDto>> CopyRoomAsync(int id);
    }
}