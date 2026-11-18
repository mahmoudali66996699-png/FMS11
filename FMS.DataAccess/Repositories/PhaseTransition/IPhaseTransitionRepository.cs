namespace FMS.DataAccess.Repositories.PhaseTransition;

public interface IPhaseTransitionRepository
{
    Task<List<int>> GetExpiredRoomIdsAsync(CancellationToken cancellationToken);
    Task TransitionPhaseAsync(int roomId, CancellationToken cancellationToken);
}
