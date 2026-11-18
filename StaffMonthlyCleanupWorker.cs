using FMS.BusinessLogic.Services.StaffCleanup;

namespace FMS;

public sealed class StaffMonthlyCleanupWorker(IServiceScopeFactory scopeFactory, ILogger<StaffMonthlyCleanupWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        try
        {
            do
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var staffCleanupService = scope.ServiceProvider.GetRequiredService<IStaffCleanupService>();
                    await staffCleanupService.CleanupPreviousMonthsAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
                catch (Exception ex) { logger.LogError(ex, "Monthly staff cleanup failed; it will be retried."); }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown also cancels the timer between database operations.
        }
    }
}
