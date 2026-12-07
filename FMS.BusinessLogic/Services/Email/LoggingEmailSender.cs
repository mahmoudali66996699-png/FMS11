using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Email;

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
        _logger.LogInformation(
            "[DEV EMAIL] To: {ToEmail} | Subject: {Subject}{NewLine}{Body}",
            toEmail, subject, Environment.NewLine, body);

        return Task.CompletedTask;
    }
}
