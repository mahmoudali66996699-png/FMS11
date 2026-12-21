using System.Text;
using System.Text.Json;
using FMS.Common.Messaging;
using FMS.Notifications.Idempotency;
using FMS.Notifications.Messaging;
using FMS.Notifications.Services.Email;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FMS.Notifications;

// Independent consumer: pulls notification messages off RabbitMQ, composes the
// email, and sends it. Only acknowledges a message once the email actually went
// out, so a crash or a restart never silently drops one.
public class NotificationConsumerService : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly RabbitMqOptions _options;
    private readonly IProcessedMessageStore _processedMessages;
    private readonly INotificationEmailComposer _composer;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<NotificationConsumerService> _logger;

    public NotificationConsumerService(
        IOptions<RabbitMqOptions> options,
        IProcessedMessageStore processedMessages,
        INotificationEmailComposer composer,
        IEmailSender emailSender,
        ILogger<NotificationConsumerService> logger)
    {
        _options = options.Value;
        _processedMessages = processedMessages;
        _composer = composer;
        _emailSender = emailSender;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await DeclareTopologyAsync(channel, stoppingToken);

        // One unacknowledged message in flight at a time per consumer: keeps
        // processing strictly in order and makes the "stop/restart" test simple
        // to reason about.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) => await HandleDeliveryAsync(channel, delivery, stoppingToken);

        await channel.BasicConsumeAsync(
            queue: RabbitMqTopology.EmailQueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation("FMS.Notifications is listening on queue '{Queue}'.", RabbitMqTopology.EmailQueueName);

        // The host shuts this service down (cancelling stoppingToken); there is
        // nothing else to drive from this loop.
        await Task.Delay(Timeout.Infinite, stoppingToken).ContinueWith(_ => { }, TaskScheduler.Default);
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs delivery, CancellationToken stoppingToken)
    {
        INotificationMessage? message;
        try
        {
            message = Deserialize(delivery);
        }
        catch (Exception ex)
        {
            // Not a transient failure — retrying would never succeed. Straight to the DLQ.
            _logger.LogError(ex, "Could not deserialize a message of type '{Type}'; dead-lettering it.", delivery.BasicProperties.Type);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, stoppingToken);
            return;
        }

        if (await _processedMessages.IsProcessedAsync(message.MessageId, stoppingToken))
        {
            _logger.LogInformation("MessageId {MessageId} was already processed; skipping (duplicate delivery).", message.MessageId);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
            return;
        }

        // One attempt only. The consumer never waits: on failure the message is parked in a
        // retry queue and the consumer immediately moves on to the next message.
        try
        {
            var (toEmail, subject, body) = _composer.Compose(message);
            await _emailSender.SendAsync(toEmail, subject, body, stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await HandleFailureAsync(channel, delivery, message, ex, stoppingToken);
            return;
        }

        await _processedMessages.TryMarkProcessedAsync(message.MessageId, stoppingToken);
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, stoppingToken);
    }

    private async Task HandleFailureAsync(
        IChannel channel, BasicDeliverEventArgs delivery, INotificationMessage message, Exception error, CancellationToken ct)
    {
        var retryCount = GetRetryCount(delivery);
        var nextQueue = RetryPolicy.NextQueue(retryCount);

        if (nextQueue is null)
        {
            _logger.LogError(error, "MessageId {MessageId} failed {Attempts} times (1 attempt + {Retries} retries); moving to the dead letter queue.",
                message.MessageId, retryCount + 1, retryCount);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false, ct);
            return;
        }

        _logger.LogWarning(error, "Attempt {Attempt} failed for MessageId {MessageId}; parking it in '{RetryQueue}'.",
            retryCount + 1, message.MessageId, nextQueue);

        var properties = new BasicProperties
        {
            Type = delivery.BasicProperties.Type,
            MessageId = delivery.BasicProperties.MessageId,
            ContentType = delivery.BasicProperties.ContentType,
            Persistent = true,
            Headers = new Dictionary<string, object?> { [RabbitMqTopology.RetryCountHeader] = retryCount + 1 }
        };

        // Publish first, ack second: a crash in between duplicates the message (the
        // processed-messages table absorbs that) instead of losing it.
        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: nextQueue,
            mandatory: false,
            basicProperties: properties,
            body: delivery.Body,
            cancellationToken: ct);
        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false, ct);
    }

    internal static int GetRetryCount(BasicDeliverEventArgs delivery)
    {
        var headers = delivery.BasicProperties.Headers;
        if (headers is null || !headers.TryGetValue(RabbitMqTopology.RetryCountHeader, out var value) || value is null)
            return 0;

        return value switch
        {
            int i => i,
            long l => (int)l,
            byte b => b,
            short s => s,
            _ => 0
        };
    }

    private static INotificationMessage Deserialize(BasicDeliverEventArgs delivery)
    {
        var json = Encoding.UTF8.GetString(delivery.Body.Span);

        return delivery.BasicProperties.Type switch
        {
            nameof(PasswordResetRequested) => Deserialize<PasswordResetRequested>(json),
            nameof(EmailVerificationRequested) => Deserialize<EmailVerificationRequested>(json),
            nameof(PasswordChanged) => Deserialize<PasswordChanged>(json),
            var type => throw new InvalidOperationException($"Unknown message type '{type}'.")
        };
    }

    private static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new InvalidOperationException($"Message body deserialized to null for type '{typeof(T).Name}'.");

    // Must match the publisher's topology exactly (FMS.BusinessLogic.RabbitMqMessagePublisher) —
    // declaring it here too means this service also works if it starts before the API does.
    private static async Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(
            exchange: RabbitMqTopology.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: RabbitMqTopology.DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        var queueArgs = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = "",
            ["x-dead-letter-routing-key"] = RabbitMqTopology.DeadLetterQueueName
        };

        await channel.QueueDeclareAsync(
            queue: RabbitMqTopology.EmailQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: queueArgs,
            cancellationToken: cancellationToken);

        // Retry queues: no consumer. When a message's time in the queue (x-message-ttl) is
        // up, RabbitMQ dead-letters it to the main exchange with the "email" routing key,
        // which puts it back on the main queue for another attempt.
        foreach (var (retryQueue, ttlMs) in RetryPolicy.Steps)
        {
            await channel.QueueDeclareAsync(
                queue: retryQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-message-ttl"] = ttlMs,
                    ["x-dead-letter-exchange"] = RabbitMqTopology.ExchangeName,
                    ["x-dead-letter-routing-key"] = RabbitMqTopology.EmailRoutingKey
                },
                cancellationToken: cancellationToken);
        }

        await channel.QueueBindAsync(
            queue: RabbitMqTopology.EmailQueueName,
            exchange: RabbitMqTopology.ExchangeName,
            routingKey: RabbitMqTopology.EmailRoutingKey,
            cancellationToken: cancellationToken);
    }
}
