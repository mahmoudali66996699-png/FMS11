using FMS.DataAccess.Data;
using FMS.DataAccess.Models;
using Microsoft.EntityFrameworkCore;

namespace FMS.DataAccess.Repositories.Phases
{
    public class PhaseRepository : GenericRepository<Phase>, IPhaseRepository
    {
        public PhaseRepository(FmsContext context) : base(context) { }

        public Task<Phase?> GetTrackedByIdAsync(int phaseId) =>
            _context.Phases.FirstOrDefaultAsync(p => p.Id == phaseId);

        public Task<bool> RoomExistsAsync(int roomId) =>
            _context.Rooms.AnyAsync(r => r.Id == roomId);

        public Task<bool> DisplayOrderTakenAsync(int roomId, short displayOrder, int? excludePhaseId = null) =>
            _context.Phases.AnyAsync(p =>
                p.RoomId == roomId &&
                p.DisplayOrder == displayOrder &&
                (excludePhaseId == null || p.Id != excludePhaseId));

        public Task<bool> HasPhaseRunsAsync(int phaseId) =>
            _context.PhaseRuns.AnyAsync(pr => pr.PhaseId == phaseId);
    }
}