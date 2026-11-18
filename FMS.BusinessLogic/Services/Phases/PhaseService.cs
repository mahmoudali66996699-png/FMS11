using FMS.BusinessLogic.DTOs.Phase;
using FMS.Common;
using FMS.DataAccess.Repositories.Phases;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Phases
{
    public class PhaseService : IPhaseService
    {
        private static readonly string[] AllowedPhaseTypes = { "Test", "Inspection" };
        private readonly IPhaseRepository _phaseRepository;
        private readonly ILogger<PhaseService> _logger;

        public PhaseService(IPhaseRepository phaseRepository, ILogger<PhaseService> logger)
        {
            _phaseRepository = phaseRepository;
            _logger = logger;
        }

        public async Task<Result<PhaseResponseDto>> AddPhaseAsync(int roomId, CreatePhaseDto dto)
        {
            if (!await _phaseRepository.RoomExistsAsync(roomId))
                return Result<PhaseResponseDto>.Fail("Room not found.", ErrorType.NotFound);

            var validation = ValidatePhaseFields(dto.Name, dto.PhaseType, dto.DurationDays, dto.DurationMinutes);
            if (validation != null)
                return Result<PhaseResponseDto>.Fail(validation);

            if (await _phaseRepository.DisplayOrderTakenAsync(roomId, dto.DisplayOrder))
                return Result<PhaseResponseDto>.Fail("Display order already used in this room.");

            try
            {
                var phase = new DataAccess.Models.Phase
                {
                    RoomId = roomId,
                    Name = dto.Name,
                    PhaseType = dto.PhaseType,
                    DurationDays = dto.DurationDays,
                    DurationMinutes = dto.DurationMinutes,
                    DisplayOrder = dto.DisplayOrder
                };

                await _phaseRepository.AddAsync(phase);
                await _phaseRepository.SaveChangesAsync();

                return Result<PhaseResponseDto>.Ok(MapToResponse(phase), "Phase added successfully.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to add a phase to room {RoomId} due to a database constraint.", roomId);
                return Result<PhaseResponseDto>.Fail("Failed to add phase due to a database constraint.", ErrorType.Conflict);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add a phase to room {RoomId}.", roomId);
                return Result<PhaseResponseDto>.Fail("Failed to add the phase.", ErrorType.Unexpected);
            }
        }

        public async Task<Result<PhaseResponseDto>> UpdatePhaseAsync(int phaseId, UpdatePhaseDto dto)
        {
            var phase = await _phaseRepository.GetTrackedByIdAsync(phaseId);
            if (phase == null)
                return Result<PhaseResponseDto>.Fail("Phase not found.", ErrorType.NotFound);

            if (await _phaseRepository.HasPhaseRunsAsync(phaseId))
                return Result<PhaseResponseDto>.Fail("Cannot update a phase that already has execution history.");

            var validation = ValidatePhaseFields(dto.Name, dto.PhaseType, dto.DurationDays, dto.DurationMinutes);
            if (validation != null)
                return Result<PhaseResponseDto>.Fail(validation);

            if (await _phaseRepository.DisplayOrderTakenAsync(phase.RoomId, dto.DisplayOrder, excludePhaseId: phaseId))
                return Result<PhaseResponseDto>.Fail("Display order already used in this room.");

            try
            {
                phase.Name = dto.Name;
                phase.PhaseType = dto.PhaseType;
                phase.DurationDays = dto.DurationDays;
                phase.DurationMinutes = dto.DurationMinutes;
                phase.DisplayOrder = dto.DisplayOrder;

                _phaseRepository.Update(phase);
                await _phaseRepository.SaveChangesAsync();

                return Result<PhaseResponseDto>.Ok(MapToResponse(phase), "Phase updated successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update phase {PhaseId}.", phaseId);
                return Result<PhaseResponseDto>.Fail("Failed to update the phase.", ErrorType.Unexpected);
            }
        }

        public async Task<Result<string>> DeletePhaseAsync(int phaseId)
        {
            var phase = await _phaseRepository.GetTrackedByIdAsync(phaseId);
            if (phase == null)
                return Result<string>.Fail("Phase not found.", ErrorType.NotFound);

            if (await _phaseRepository.HasPhaseRunsAsync(phaseId))
                return Result<string>.Fail("Cannot delete a phase that already has execution history.");

            try
            {
                _phaseRepository.Delete(phase);
                await _phaseRepository.SaveChangesAsync();

                return Result<string>.Ok("Deleted", "Phase deleted successfully.");
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Failed to delete phase {PhaseId} due to a database constraint.", phaseId);
                return Result<string>.Fail("Cannot delete this phase because it has related data.", ErrorType.Conflict);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete phase {PhaseId}.", phaseId);
                return Result<string>.Fail("Failed to delete the phase.", ErrorType.Unexpected);
            }
        }

        private static string? ValidatePhaseFields(string name, string phaseType, short durationDays, int? durationMinutes)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "Phase name is required.";

            if (!AllowedPhaseTypes.Contains(phaseType))
                return "Phase type must be 'Test' or 'Inspection'.";

            if (durationDays <= 0)
                return "Duration days must be greater than zero.";

            if (durationMinutes.HasValue && durationMinutes.Value <= 0)
                return "Duration minutes must be greater than zero.";

            return null;
        }

        private static PhaseResponseDto MapToResponse(DataAccess.Models.Phase phase) => new()
        {
            Id = phase.Id,
            Name = phase.Name,
            PhaseType = phase.PhaseType,
            DurationDays = phase.DurationDays,
            DurationMinutes = phase.DurationMinutes,
            DisplayOrder = phase.DisplayOrder
        };
    }
}