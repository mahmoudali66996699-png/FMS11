using FMS.BusinessLogic.DTOs.Viewer;
using FMS.Common;
using FMS.DataAccess.Repositories.Rooms;
using FMS.DataAccess.Repositories.Tasks;

namespace FMS.BusinessLogic.Services.Viewer
{
    public class ViewerService : IViewerService
    {
        private readonly IRoomRepository _roomRepository;
        private readonly ITaskRepository _taskRepository;

        public ViewerService(IRoomRepository roomRepository, ITaskRepository taskRepository)
        {
            _roomRepository = roomRepository;
            _taskRepository = taskRepository;
        }

        public async Task<Result<ViewerRoomDto>> GetRoomViewAsync(int roomId)
        {
            var room = await _roomRepository.GetByIdWithFloorAsync(roomId);
            if (room == null)
                return Result<ViewerRoomDto>.Fail("Room not found.", ErrorType.NotFound);

            var phase = await _roomRepository.GetPhaseSummaryAsync(roomId);
            var tasks = await _taskRepository.GetAllTasksByRoomAsync(roomId);

            var items = tasks
                .Select(t => new ViewerTaskDto
                {
                    RoomTaskColumnId = t.RoomTaskColumnId,
                    Description = t.Description ?? string.Empty,
                    Status = t.Status,
                    CompletedAt = t.CompletedAt.HasValue ? DateTime.SpecifyKind(t.CompletedAt.Value, DateTimeKind.Utc) : null,
                    Note = t.Note,
                    ExecutorName = t.ExecutorName
                })
                .ToList();

            return Result<ViewerRoomDto>.Ok(new ViewerRoomDto
            {
                RoomId = room.Id,
                RoomName = room.Name,
                FloorCode = room.Floor.Code,
                QrCodeToken = room.QrCodeToken,
                PhaseName = phase?.PhaseName,
                PhaseType = phase?.PhaseType,
                PhaseEndsAt = phase?.PhaseEndsAt,
                TotalTasks = items.Count,
                DoneTasks = items.Count(t => string.Equals(t.Status, "Done", StringComparison.OrdinalIgnoreCase)),
                Tasks = items
            });
        }
    }
}
