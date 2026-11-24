namespace FMS.BusinessLogic.Services.Email;

public interface IEmailOutboxDispatchService
{
    Task ProcessPendingAsync(CancellationToken cancellationToken);
}
