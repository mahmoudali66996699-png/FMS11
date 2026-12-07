using FMS.BusinessLogic.Services.Notifications;
using FMS.DataAccess.Repositories.PhaseTransition;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.PhaseTransition;

public sealed class PhaseTransitionService(
    IPhaseTransitionRepository repository,
    INotificationService notificationService,
    ILogger<PhaseTransitionService> logger)
    : IPhaseTransitionService
{
    public async Task ProcessExpiredPhasesAsync(CancellationToken cancellationToken)
    {
        var roomIds = await repository.GetExpiredRoomIdsAsync(cancellationToken);

        foreach (var roomId in roomIds)
        {
            try
            {
                // The room's tasks belong to the run that is about to be archived, so this has to run first.
                await notificationService.NotifyIfIncompleteBeforeTransitionAsync(roomId, cancellationToken);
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
