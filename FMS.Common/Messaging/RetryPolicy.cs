namespace FMS.Common.Messaging;

// Decides where a failed message goes next. Pure logic (no RabbitMQ) so it can be unit tested.
// 1 first attempt + 3 retries = 4 attempts in total, with exponential backoff 10s, 30s, 90s.
public static class RetryPolicy
{
    public const int MaxRetries = 3;

    // Queue name and its TTL in milliseconds, indexed by how many retries already happened.
    public static readonly IReadOnlyList<(string Queue, int TtlMs)> Steps = new[]
    {
        (RabbitMqTopology.RetryQueue10s, 10_000),
        (RabbitMqTopology.RetryQueue30s, 30_000),
        (RabbitMqTopology.RetryQueue90s, 90_000)
    };

    // retryCount = how many times this message was already sent to a retry queue.
    // Returns the retry queue to use next, or null when it must go to the dead letter queue.
    public static string? NextQueue(int retryCount) =>
        retryCount >= 0 && retryCount < MaxRetries ? Steps[retryCount].Queue : null;
}
