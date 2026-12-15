using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;

/// <summary>
/// Handles the messages of one queue. The consumer resolves it in a new scope for every message, so a scoped
/// <c>DbContext</c> is never shared between messages.
/// </summary>
public interface IMessageHandler
{
    /// <summary>Handles one message. Throw <see cref="Exceptions.PermanentMessageException"/> when retrying cannot help.</summary>
    /// <param name="message">The delivered message.</param>
    /// <param name="cancellationToken">Cancelled when the host stops.</param>
    Task HandleAsync(
        IncomingMessage message,
        CancellationToken cancellationToken);
}
