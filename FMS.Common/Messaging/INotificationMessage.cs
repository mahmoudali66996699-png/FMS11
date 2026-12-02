namespace FMS.Common.Messaging;

public interface INotificationMessage
{
    Guid MessageId { get; }
    DateTimeOffset OccurredAt { get; }
}
