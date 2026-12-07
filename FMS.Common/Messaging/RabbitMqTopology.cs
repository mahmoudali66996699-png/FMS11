namespace FMS.Common.Messaging;

// Shared by the publisher (FMS.BusinessLogic) and the consumer (FMS.Notifications)
// so both sides declare the exact same exchange/queue names.
public static class RabbitMqTopology
{
    public const string ExchangeName = "notifications";
    public const string EmailQueueName = "notifications.email";
    public const string EmailRoutingKey = "email";
    public const string DeadLetterQueueName = "notifications.email.dlq";
}
