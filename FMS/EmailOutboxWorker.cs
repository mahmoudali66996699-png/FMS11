using FMS.BusinessLogic.Services.Email;

namespace FMS;

/// <summary>Sends queued system emails (password resets, confirmations, ...) while the API host is running.</summary>
public sealed class EmailOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<EmailOutboxWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        try
        {
            do
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var dispatchService = scope.ServiceProvider.GetRequiredService<IEmailOutboxDispatchService>();
                    await dispatchService.ProcessPendingAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Could not process the email outbox. The next check will retry.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutdown also cancels the timer between database operations.
        }
    }
}
