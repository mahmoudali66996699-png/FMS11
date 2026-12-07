namespace FMS.Common.Messaging;

public sealed record PasswordResetRequested(
    Guid MessageId,
    DateTimeOffset OccurredAt,
    string RecipientEmail,
    string Username,
    string Token) : INotificationMessage;
