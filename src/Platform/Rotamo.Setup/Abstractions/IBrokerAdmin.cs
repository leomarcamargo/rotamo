using Rotamo.Contracts.Topologies;

namespace Rotamo.Setup.Abstractions;

/// <summary>
/// The broker operations needed to declare the topology. Declaring again is idempotent for an identical definition; the
/// broker refuses a queue that exists with different arguments, so changing one needs a new queue.
/// </summary>
public interface IBrokerAdmin
{
    /// <summary>Declares a durable topic exchange.</summary>
    /// <param name="name">The exchange name.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the exchange exists.</returns>
    Task DeclareExchangeAsync(
        string name,
        CancellationToken cancellationToken);

    /// <summary>Declares a durable quorum queue.</summary>
    /// <param name="queue">The queue to declare.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the queue exists.</returns>
    Task DeclareQueueAsync(
        QueueDefinition queue,
        CancellationToken cancellationToken);

    /// <summary>Binds a queue to an exchange with a routing key.</summary>
    /// <param name="exchange">The exchange name.</param>
    /// <param name="queue">The queue name.</param>
    /// <param name="routingKey">The routing key.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>A task that completes when the binding exists.</returns>
    Task BindAsync(
        string exchange,
        string queue,
        string routingKey,
        CancellationToken cancellationToken);
}
