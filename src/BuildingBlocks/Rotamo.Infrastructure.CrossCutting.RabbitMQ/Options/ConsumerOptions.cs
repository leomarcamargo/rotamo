namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Options;

/// <summary>Settings of one consumer.</summary>
public sealed class ConsumerOptions
{
    /// <summary>Gets or sets the queue to read.</summary>
    public string Queue { get; set; } = string.Empty;

    /// <summary>Gets or sets how many unacknowledged messages the broker delivers at once.</summary>
    public ushort PrefetchCount { get; set; } = 10;

    /// <summary>
    /// Gets or sets how many messages are handled at the same time. Keep it at 1 for a queue whose messages must be
    /// handled in order.
    /// </summary>
    public ushort ConcurrentMessages { get; set; } = 1;
}
