namespace Rotamo.Contracts.Topologies;

/// <summary>A durable quorum queue owned by one consuming service, such as <c>billing.rides-events</c>.</summary>
/// <param name="Name">The queue name.</param>
/// <param name="SingleActiveConsumer">Whether only one consumer at a time receives messages, which keeps their order.</param>
/// <param name="MessageTtl">How long a message waits before it is dead-lettered, for the delay queues.</param>
/// <param name="DeadLetterExchange">Where expired messages go. An empty name is the default exchange.</param>
/// <param name="DeadLetterRoutingKey">The routing key used when dead-lettering.</param>
public sealed record QueueDefinition(
    string Name,
    bool SingleActiveConsumer = false,
    TimeSpan? MessageTtl = null,
    string? DeadLetterExchange = null,
    string? DeadLetterRoutingKey = null);
