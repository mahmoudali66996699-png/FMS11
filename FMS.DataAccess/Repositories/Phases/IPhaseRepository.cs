using FMS.DataAccess.Models;

namespace FMS.DataAccess.Repositories.Phases
{
    public interface IPhaseRepository : IGenericRepository<Phase>
    {
        Task<Phase?> GetTrackedByIdAsync(int phaseId);
        Task<bool> RoomExistsAsync(int roomId);
        Task<bool> DisplayOrderTakenAsync(int roomId, short displayOrder, int? excludePhaseId = null);
        Task<bool> HasPhaseRunsAsync(int phaseId);
    }
}