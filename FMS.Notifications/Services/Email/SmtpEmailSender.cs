using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace FMS.Notifications.Services.Email;

// MailKit instead of System.Net.Mail.SmtpClient: SmtpClient cannot do implicit TLS
// (port 465), and some networks silently drop STARTTLS on 587.
public class SmtpEmailSender : IEmailSender
{
    private const int ImplicitTlsPort = 465;
    private const int TimeoutMilliseconds = 15000;

    private readonly SmtpOptions _options;

    public SmtpEmailSender(IOptions<SmtpOptions> options)
    {
        _options = options.Value;
    }

    public async Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        var security = !_options.EnableSsl
            ? SecureSocketOptions.None
            : _options.Port == ImplicitTlsPort
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls;

        using var client = new SmtpClient { Timeout = TimeoutMilliseconds };
        await client.ConnectAsync(_options.Host, _options.Port, security, cancellationToken);

        if (!string.IsNullOrEmpty(_options.Username))
            await client.AuthenticateAsync(_options.Username, _options.Password ?? string.Empty, cancellationToken);

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
