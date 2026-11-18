using FMS.DataAccess.Repositories.PhaseTransition;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.PhaseTransition;

public sealed class PhaseTransitionService(IPhaseTransitionRepository repository, ILogger<PhaseTransitionService> logger)
    : IPhaseTransitionService
{
    public async Task ProcessExpiredPhasesAsync(CancellationToken cancellationToken)
    {
        var roomIds = await repository.GetExpiredRoomIdsAsync(cancellationToken);

        foreach (var roomId in roomIds)
        {
            try
            {
                await repository.TransitionPhaseAsync(roomId, cancellationToken);
                logger.LogInformation("Checked phase transition for room {RoomId}.", roomId);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Phase transition failed for room {RoomId}; it will be retried.", roomId);
            }
        }
    }
}
