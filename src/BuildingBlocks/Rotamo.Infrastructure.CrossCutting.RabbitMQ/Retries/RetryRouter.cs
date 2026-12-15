using Rotamo.Contracts.Topologies;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Retries;

/// <summary>Chooses the delay queue for the next attempt of a message (ADR 0030).</summary>
public static class RetryRouter
{
    /// <summary>Gets the delay queue that holds a message that failed after <paramref name="attempt"/> retries.</summary>
    /// <param name="queue">The queue the consumer reads.</param>
    /// <param name="attempt">How many times the message was already retried, zero on the first delivery.</param>
    /// <returns>The delay queue name, or <see langword="null"/> when the delays are exhausted.</returns>
    public static string? NextDelayQueue(
        string queue,
        int attempt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queue);

        var delays = RetryDelay.Defaults;

        if (attempt < 0 || attempt >= delays.Count)
            return null;

        return delays[attempt].QueueName(queue);
    }
}
