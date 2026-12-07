namespace FMS.Common.Messaging;

public sealed record PasswordChanged(
    Guid MessageId,
    DateTimeOffset OccurredAt,
    string RecipientEmail) : INotificationMessage;
