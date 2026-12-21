using FMS.Common.Messaging;
using Xunit;

namespace FMS.Tests;

public sealed class RetryPolicyTests
{
    [Theory]
    [InlineData(0, RabbitMqTopology.RetryQueue10s)]
    [InlineData(1, RabbitMqTopology.RetryQueue30s)]
    [InlineData(2, RabbitMqTopology.RetryQueue90s)]
    public void EachRetryUsesALongerQueue(int retryCount, string expectedQueue)
    {
        Assert.Equal(expectedQueue, RetryPolicy.NextQueue(retryCount));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(100)]
    public void AfterThreeRetriesTheMessageGoesToTheDeadLetterQueue(int retryCount)
    {
        Assert.Null(RetryPolicy.NextQueue(retryCount));
    }

    [Fact]
    public void ANegativeCountNeverRetriesForever()
    {
        Assert.Null(RetryPolicy.NextQueue(-1));
    }

    [Fact]
    public void AMessageThatAlwaysFailsIsAttemptedFourTimesThenDeadLettered()
    {
        // Mirrors the consumer: attempt, on failure read the count, retry or dead-letter.
        var retryCount = 0;
        var attempts = 0;
        var visited = new List<string>();

        while (true)
        {
            attempts++;
            var next = RetryPolicy.NextQueue(retryCount);
            if (next is null) break;
            visited.Add(next);
            retryCount++;
        }

        Assert.Equal(4, attempts);
        Assert.Equal(
            new[] { RabbitMqTopology.RetryQueue10s, RabbitMqTopology.RetryQueue30s, RabbitMqTopology.RetryQueue90s },
            visited);
    }

    [Fact]
    public void RetryQueueTimesGrowExponentially()
    {
        Assert.Equal(new[] { 10_000, 30_000, 90_000 }, RetryPolicy.Steps.Select(s => s.TtlMs).ToArray());
    }
}
