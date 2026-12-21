namespace FMS.Common.Messaging;

// Shared by the publisher (FMS.BusinessLogic) and the consumer (FMS.Notifications)
// so both sides declare the exact same exchange/queue names.
public static class RabbitMqTopology
{
    public const string ExchangeName = "notifications";
    public const string EmailQueueName = "notifications.email";
    public const string EmailRoutingKey = "email";
    public const string DeadLetterQueueName = "notifications.email.dlq";

    // Retry queues: nobody consumes from them. A failed message waits here until the
    // queue's x-message-ttl expires, then RabbitMQ dead-letters it back to the main queue.
    public const string RetryQueue10s = "notifications.email.retry.10s";
    public const string RetryQueue30s = "notifications.email.retry.30s";
    public const string RetryQueue90s = "notifications.email.retry.90s";

    // Header on the message itself (not in memory) so the count survives restarts.
    public const string RetryCountHeader = "x-retry-count";
}
