namespace FMS.BusinessLogic.Services.PhaseTransition;

public interface IPhaseTransitionService
{
    Task ProcessExpiredPhasesAsync(CancellationToken cancellationToken);
}
