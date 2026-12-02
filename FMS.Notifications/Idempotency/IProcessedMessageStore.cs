namespace FMS.Notifications.Idempotency;

public interface IProcessedMessageStore
{
    Task<bool> IsProcessedAsync(Guid messageId, CancellationToken cancellationToken = default);

    // True if this call recorded it (first time); false if another delivery
    // already won the race and recorded it first.
    Task<bool> TryMarkProcessedAsync(Guid messageId, CancellationToken cancellationToken = default);
}
