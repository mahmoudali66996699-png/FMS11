namespace FMS.Notifications.Services.Email;

// Development-only stand-in: never contacts a real mail server, just makes the
// message visible so the link/code can be copied straight out of the console.
public class LoggingEmailSender : IEmailSender
{
    private readonly ILogger<LoggingEmailSender> _logger;

    public LoggingEmailSender(ILogger<LoggingEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        // Test hook for the retry queue: addresses ending in @fail.test always fail.
        if (toEmail.EndsWith("@fail.test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Simulated send failure for {toEmail}.");

        _logger.LogInformation(
            "[DEV EMAIL] To: {ToEmail} | Subject: {Subject}{NewLine}{Body}",
            toEmail, subject, Environment.NewLine, body);

        return Task.CompletedTask;
    }
}
