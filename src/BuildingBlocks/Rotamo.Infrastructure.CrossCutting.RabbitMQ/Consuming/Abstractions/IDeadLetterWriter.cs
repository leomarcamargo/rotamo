using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;

/// <summary>
/// Parks a message that failed for good. The service implements it over its database. When it throws, the consumer
/// does not acknowledge the message, so it returns to its queue (ADR 0030). It is resolved in a new scope per call.
/// </summary>
public interface IDeadLetterWriter
{
    /// <summary>Stores the message.</summary>
    /// <param name="message">The message and why it failed.</param>
    /// <param name="cancellationToken">Cancelled when the host stops.</param>
    Task WriteAsync(
        DeadLetterMessage message,
        CancellationToken cancellationToken);
}
