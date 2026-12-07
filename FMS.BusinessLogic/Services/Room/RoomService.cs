using FMS.BusinessLogic.DTOs.Phase;
using FMS.BusinessLogic.DTOs.Rooms;
using FMS.BusinessLogic.DTOs.RoomsResponse;
using FMS.Common;
using FMS.DataAccess.Repositories.Rooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Rooms
{
    public class RoomService : IRoomService
    {
        private readonly IRoomRepository _roomRepository;
        private readonly ILogger<RoomService> _logger;

        public RoomService(IRoomRepository roomRepository, ILogger<RoomService> logger)
        {
            _roomRepository = roomRepository;
            _logger = logger;
        }

        private static DateTime? AsUtc(DateTime? d) =>
            d.HasValue ? DateTime.SpecifyKind(d.Value, DateTimeKind.Utc) : null;

        public async Task<List<RoomList>> GetAllRoomsAsync()
        {
            var flat = await _roomRepository.GetAllRoomsAsync();

            return flat
                .GroupBy(r => new { r.FloorId, r.FloorCode })
                .Select(f => new RoomList
                {
                    Id = f.Key.FloorId,
                    FloorCode = f.Key.FloorCode,
                    Categories = f
                        .Where(r => r.category_id != null)
                        .GroupBy(r => new { r.category_id, r.category_name })
                        .Select(c => new CategoryInfoDto
                        {
                            Id = c.Key.category_id!.Value,
                            Name = c.Key.category_name!,
                            Rooms = c
                                .Where(r => r.room_id != null)
                                .Select(r => new RoomInfoDto
                                {
                                    Id = r.room_id!.Value,
                                    Name = r.room_name!,
                                    QrCodeToken = r.qr_code_token,
                                    PhaseType = r.phase_type,
                                    PhaseEndsAt = AsUtc(r.PhaseEndsAt),
                                    HasIncompleteTasks = r.HasIncompleteTasks
                                }).ToList()
                        }).ToList()
                })
                .ToList();
        }

        public async Task<Result<RoomResponseDto>> GetRoomByIdAsync(int id)
        {
            var room = await _roomRepository.GetTrackedRoomWithPhasesAsync(id);

            if (room == null)
                return Result<RoomResponseDto>.Fail("Room not found.", ErrorType.NotFound);

            return Result<RoomResponseDto>.Ok(MapToResponse(room));
        }

        public async Task<Result<RoomResponseDto>> CreateRoomAsync(CreateRoomDto dto)
        {
            if (!await _roomRepository.FloorExistsAsync(dto.FloorId))
                return Result<RoomResponseDto>.Fail("Invalid floor.");

            if (dto.Phases == null || dto.Phases.Count == 0)
                return Result<RoomResponseDto>.Fail("Phases are required.");

            if (await _roomRepository.RoomExistsAsync(dto.FloorId, dto.Name))
                return Result<RoomResponseDto>.Fail("There is a room with the same name.");

            if (!await _roomRepository.CategoryBelongsToFloorAsync(dto.CategoryId, dto.FloorId))
                return Result<RoomResponseDto>.Fail("Category does not belong to this floor.");

            if (dto.Phases.Any(p => string.IsNullOrWhiteSpace(p.Name) || (p.PhaseType != "Test" && p.PhaseType != "Inspection") || p.DurationDays <= 0 || (p.DurationMinutes.HasValue && p.DurationMinutes <= 0)))
                return Result<RoomResponseDto>.Fail("Invalid phase name, type or duration.");

            var room = new DataAccess.Models.Room
            {
                Name = dto.Name,
                FloorId = dto.FloorId,
                CategoryId = dto.CategoryId,
                QrCodeToken = Guid.NewGuid().ToString("N")
            };

            var phases = dto.Phases
                .Select(p => new DataAccess.Models.Phase
                {
                    Name = p.Name,
                    PhaseType = p.PhaseType,
                    DurationDays = p.DurationDays,
                    DurationMinutes = p.DurationMinutes,
                    DisplayOrder = p.DisplayOrder
                })
                .ToList();

            var created = await _roomRepository.CreateRoomWithPhasesAsync(room, phases);

            return Result<RoomResponseDto>.Ok(MapToResponse(created));
        }

        public async Task<Result<RoomResponseDto>> UpdateRoomAsync(int id, UpdateRoomDto dto)
        {
            var room = await _roomRepository.GetTrackedRoomWithPhasesAsync(id);

            if (room == null)
                return Result<RoomResponseDto>.Fail("Room not found.", ErrorType.NotFound);

            if (string.IsNullOrWhiteSpace(dto.Name))
                return Result<RoomResponseDto>.Fail("Room name is required.");

            if (!await _roomRepository.FloorExistsAsync(dto.FloorId))
                return Result<RoomResponseDto>.Fail("Invalid floor.");

            if (await _roomRepository.RoomExistsAsync(dto.FloorId, dto.Name, excludeRoomId: id))
                return Result<RoomResponseDto>.Fail("There is a room with the same name.");

            if (!await _roomRepository.CategoryBelongsToFloorAsync(dto.CategoryId, dto.FloorId))
                return Result<RoomResponseDto>.Fail("Category does not belong to this floor.");

            try
            {
                room.Name = dto.Name;
                room.FloorId = dto.FloorId;
                room.CategoryId = dto.CategoryId;

                _roomRepository.Update(room);
                await _roomRepository.SaveChangesAsync();

                return Result<RoomResponseDto>.Ok(MapToResponse(room), "Room updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update room {RoomId}.", id);
                return Result<RoomResponseDto>.Fail("Failed to update the room.", ErrorType.Unexpected);
            }
        }

        public async Task<Result<string>> DeleteRoomAsync(int id)
        {
            // Let the existing database cascades delete phases with their room in one statement.
            // Loading phases here makes EF delete them first, conflicting with phase-run FKs.
            var room = await _roomRepository.GetByIdAsync(id);

            if (room == null)
                return Result<string>.Fail("Room not found.", ErrorType.NotFound);

            try
            {
                await _roomRepository.DeleteRoomWithRelatedDataAsync(room);

                return Result<string>.Ok("Deleted", "Room deleted successfully.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to delete room {RoomId} due to a database constraint.", id);
                return Result<string>.Fail(
                    "Failed to delete this room and its related data. No changes were saved.", ErrorType.Conflict);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete room {RoomId}.", id);
                return Result<string>.Fail("Failed to delete the room.", ErrorType.Unexpected);
            }
        }

        public async Task<Result<RoomResponseDto>> CopyRoomAsync(int id)
        {
            var source = await _roomRepository.GetTrackedRoomWithPhasesAsync(id);

            if (source == null)
                return Result<RoomResponseDto>.Fail("Room not found.", ErrorType.NotFound);

            var newName = await NextCopyNameAsync(source.FloorId, source.Name);

            var room = new DataAccess.Models.Room
            {
                Name = newName,
                FloorId = source.FloorId,
                CategoryId = source.CategoryId,
                QrCodeToken = Guid.NewGuid().ToString("N")
            };

            var phases = source.Phases
                .Select(p => new DataAccess.Models.Phase
                {
                    Name = p.Name,
                    PhaseType = p.PhaseType,
                    DurationDays = p.DurationDays,
                    DurationMinutes = p.DurationMinutes,
                    DisplayOrder = p.DisplayOrder
                })
                .ToList();

            var sourceTasks = await _roomRepository.GetActiveTaskColumnsAsync(id);

            var taskColumns = sourceTasks
                .Select(t => new DataAccess.Models.RoomTaskColumn
                {
                    Description = t.Description,
                    DisplayOrder = t.DisplayOrder,
                    IsActive = true,
                    ShowStatus = t.ShowStatus,
                    ShowNote = t.ShowNote,
                    ShowCompleted = t.ShowCompleted,
                    ShowExecutor = t.ShowExecutor
                })
                .ToList();

            try
            {
                var created = await _roomRepository.CreateRoomCopyAsync(room, phases, taskColumns);

                return Result<RoomResponseDto>.Ok(MapToResponse(created), "Room copied successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to copy room {RoomId}.", id);
                return Result<RoomResponseDto>.Fail("Failed to copy the room.", ErrorType.Unexpected);
            }
        }

        private async Task<string> NextCopyNameAsync(int floorId, string sourceName)
        {
            var candidate = $"{sourceName} (Copy)";
            var attempt = 1;

            while (await _roomRepository.RoomExistsAsync(floorId, candidate))
            {
                attempt++;
                candidate = $"{sourceName} (Copy {attempt})";
            }

            return candidate;
        }

        private static RoomResponseDto MapToResponse(DataAccess.Models.Room room) => new()
        {
            Id = room.Id,
            Name = room.Name,
            FloorId = room.FloorId,
            CategoryId = room.CategoryId,
            QrCodeToken = room.QrCodeToken,
            Phases = room.Phases
                .Select(p => new PhaseResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    PhaseType = p.PhaseType,
                    DurationDays = p.DurationDays,
                    DurationMinutes = p.DurationMinutes,
                    DisplayOrder = p.DisplayOrder
                })
                .ToList()
        };
    }
}
