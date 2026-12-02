using System.Text.Json;
using FMS.BusinessLogic.Services.Messaging;
using FMS.Common.Messaging;
using FMS.DataAccess.Repositories.EmailOutbox;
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
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<EmailOutboxDispatchService> _logger;
    private readonly TimeProvider _timeProvider;

    public EmailOutboxDispatchService(
        IEmailOutboxRepository outboxRepository,
        IMessagePublisher messagePublisher,
        ILogger<EmailOutboxDispatchService> logger,
        TimeProvider timeProvider)
    {
        _outboxRepository = outboxRepository;
        _messagePublisher = messagePublisher;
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
            await PublishMessageAsync(message, cancellationToken);

            message.Status = "Published";
            message.SentAt = _timeProvider.GetUtcNow().UtcDateTime;
            // The raw token (or any other sensitive content) must not linger once published.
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

    // Building the email body (subject, link text) is now FMS.Notifications'
    // job — this only translates the outbox row into the matching contract.
    private Task PublishMessageAsync(FMS.DataAccess.Models.EmailOutbox message, CancellationToken cancellationToken)
    {
        var toEmail = message.RecipientUser.Email;
        var occurredAt = _timeProvider.GetUtcNow();

        switch (message.MessageType)
        {
            case "PasswordReset":
            {
                var data = ReadTokenPayload(message);
                var contract = new PasswordResetRequested(Guid.NewGuid(), occurredAt, toEmail, data.Username, data.Token);
                return _messagePublisher.PublishAsync(contract, cancellationToken);
            }

            case "EmailVerification":
            {
                var data = ReadTokenPayload(message);
                var contract = new EmailVerificationRequested(Guid.NewGuid(), occurredAt, toEmail, data.Username, data.Token);
                return _messagePublisher.PublishAsync(contract, cancellationToken);
            }

            case "PasswordChanged":
            {
                var contract = new PasswordChanged(Guid.NewGuid(), occurredAt, toEmail);
                return _messagePublisher.PublishAsync(contract, cancellationToken);
            }

            default:
                throw new InvalidOperationException($"Unknown email message type '{message.MessageType}'.");
        }
    }

    private TokenEmailData ReadTokenPayload(FMS.DataAccess.Models.EmailOutbox message) =>
        JsonSerializer.Deserialize<TokenEmailData>(message.Payload!, PayloadJsonOptions)
            ?? throw new InvalidOperationException($"Email outbox message {message.Id} has an unreadable {message.MessageType} payload.");

    // Payload shared by every email that carries a one-time link.
    private sealed record TokenEmailData(string Token, string Username);
}
