using FMS.BusinessLogic.Services.PhaseTransition;

namespace FMS;

/// <summary>Checks for expired phase runs while the API host is running.</summary>
public sealed class PhaseTransitionWorker(IServiceScopeFactory scopeFactory, ILogger<PhaseTransitionWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            do
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var phaseTransitionService = scope.ServiceProvider.GetRequiredService<IPhaseTransitionService>();
                    await phaseTransitionService.ProcessExpiredPhasesAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Could not check for expired phases. The next check will retry.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown also cancels the timer between database operations.
        }
    }
}
