using FMS.BusinessLogic.DTOs.Phase;
using FMS.Common;

namespace FMS.BusinessLogic.Services.Phases
{
    public interface IPhaseService
    {
        Task<Result<PhaseResponseDto>> AddPhaseAsync(int roomId, CreatePhaseDto dto);
        Task<Result<PhaseResponseDto>> UpdatePhaseAsync(int phaseId, UpdatePhaseDto dto);
        Task<Result<string>> DeletePhaseAsync(int phaseId);
    }
}