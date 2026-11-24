using System.Text.Json;
using FMS.DataAccess.Repositories.EmailOutbox;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FMS.BusinessLogic.Services.Email;

public class EmailOutboxDispatchService : IEmailOutboxDispatchService
{
    private const int BatchSize = 20;
    private const int MaxAttempts = 5;

    private static readonly JsonSerializerOptions PayloadJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IEmailOutboxRepository _outboxRepository;
    private readonly IEmailSender _emailSender;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailOutboxDispatchService> _logger;
    private readonly TimeProvider _timeProvider;

    public EmailOutboxDispatchService(
        IEmailOutboxRepository outboxRepository,
        IEmailSender emailSender,
        IConfiguration configuration,
        ILogger<EmailOutboxDispatchService> logger,
        TimeProvider timeProvider)
    {
        _outboxRepository = outboxRepository;
        _emailSender = emailSender;
        _configuration = configuration;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task ProcessPendingAsync(CancellationToken cancellationToken)
    {
        var batch = await _outboxRepository.ClaimPendingBatchAsync(BatchSize);

        // One message's failure must not stop the rest of the batch.
        foreach (var message in batch)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await ProcessOneAsync(message, cancellationToken);
        }
    }

    private async Task ProcessOneAsync(FMS.DataAccess.Models.EmailOutbox message, CancellationToken cancellationToken)
    {
        try
        {
            var (toEmail, subject, body) = BuildEmail(message);
            await _emailSender.SendAsync(toEmail, subject, body, cancellationToken);

            message.Status = "Sent";
            message.SentAt = _timeProvider.GetUtcNow().UtcDateTime;
            // The raw token (or any other sensitive content) must not linger once sent.
            message.Payload = null;
        }
        catch (Exception ex)
        {
            message.Attempts++;

            if (message.Attempts >= MaxAttempts)
            {
                message.Status = "Failed";
                _logger.LogError(ex, "Email outbox message {Id} failed permanently after {Attempts} attempts.", message.Id, message.Attempts);
            }
            else
            {
                var backoffMinutes = Math.Pow(2, message.Attempts - 1);
                message.NextAttemptAt = _timeProvider.GetUtcNow().UtcDateTime.AddMinutes(backoffMinutes);
                _logger.LogWarning(ex, "Email outbox message {Id} failed on attempt {Attempts}; retrying at {NextAttemptAt:u}.", message.Id, message.Attempts, message.NextAttemptAt);
            }
        }

        // Saved per message, not once for the whole batch, so a crash mid-batch
        // never loses the messages that already succeeded.
        _outboxRepository.Update(message);
        await _outboxRepository.SaveChangesAsync();
    }

    private (string ToEmail, string Subject, string Body) BuildEmail(FMS.DataAccess.Models.EmailOutbox message)
    {
        var toEmail = message.RecipientUser.Email;

        switch (message.MessageType)
        {
            case "PasswordReset":
            {
                var data = JsonSerializer.Deserialize<PasswordResetEmailData>(message.Payload!, PayloadJsonOptions)
                    ?? throw new InvalidOperationException($"Email outbox message {message.Id} has an unreadable PasswordReset payload.");

                var baseUrl = _configuration["App:FrontendBaseUrl"]?.TrimEnd('/')
                    ?? throw new InvalidOperationException("App:FrontendBaseUrl is not configured.");
                var link = $"{baseUrl}/reset-password?token={data.Token}";

                var subject = "Password reset request";
                var body =
                    $"Hello {data.Username},\n\n" +
                    "Use the link below to reset your password. It expires in 30 minutes and can only be used once.\n\n" +
                    $"{link}\n\n" +
                    "If you did not request this, you can safely ignore this email.";

                return (toEmail, subject, body);
            }

            case "PasswordChanged":
            {
                var subject = "Your password was changed";
                var body = "Your password was just changed. If this wasn't you, contact an administrator immediately.";
                return (toEmail, subject, body);
            }

            default:
                throw new InvalidOperationException($"Unknown email message type '{message.MessageType}'.");
        }
    }

    private sealed record PasswordResetEmailData(string Token, string Username);
}
