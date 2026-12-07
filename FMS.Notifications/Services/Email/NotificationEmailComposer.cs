using FMS.Common.Messaging;
using Microsoft.Extensions.Configuration;

namespace FMS.Notifications.Services.Email;

// Moved here from FMS.BusinessLogic.EmailOutboxDispatchService: composing the
// email body is this service's job now, not the API's.
public class NotificationEmailComposer : INotificationEmailComposer
{
    private readonly IConfiguration _configuration;

    public NotificationEmailComposer(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public (string ToEmail, string Subject, string Body) Compose(INotificationMessage message) => message switch
    {
        PasswordResetRequested m => (
            m.RecipientEmail,
            "Password reset request",
            $"Hello {m.Username},\n\n" +
            "Use the link below to reset your password. It expires in 30 minutes and can only be used once.\n\n" +
            $"{FrontendBaseUrl()}/reset-password?token={m.Token}\n\n" +
            "If you did not request this, you can safely ignore this email."),

        EmailVerificationRequested m => (
            m.RecipientEmail,
            "Verify your email address",
            $"Hello {m.Username},\n\n" +
            "Use the link below to confirm this email address for your account. It expires in 24 hours and can only be used once.\n\n" +
            $"{FrontendBaseUrl()}/verify-email?token={m.Token}\n\n" +
            "If you did not create an account, you can safely ignore this email."),

        PasswordChanged m => (
            m.RecipientEmail,
            "Your password was changed",
            "Your password was just changed. If this wasn't you, contact an administrator immediately."),

        _ => throw new InvalidOperationException($"Unknown notification message type '{message.GetType().Name}'.")
    };

    private string FrontendBaseUrl() =>
        _configuration["App:FrontendBaseUrl"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("App:FrontendBaseUrl is not configured.");
}
