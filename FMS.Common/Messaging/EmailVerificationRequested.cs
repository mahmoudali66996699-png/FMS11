namespace FMS.Common.Messaging;

public sealed record EmailVerificationRequested(
    Guid MessageId,
    DateTimeOffset OccurredAt,
    string RecipientEmail,
    string Username,
    string Token) : INotificationMessage;
