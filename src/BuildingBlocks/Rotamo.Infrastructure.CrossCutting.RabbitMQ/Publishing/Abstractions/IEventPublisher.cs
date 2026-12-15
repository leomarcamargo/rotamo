using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

/// <summary>Publishes a message and waits until the broker has taken responsibility for it.</summary>
public interface IEventPublisher
{
    /// <summary>
    /// Publishes with publisher confirms and the <c>mandatory</c> flag. It returns only after the broker confirms.
    /// </summary>
    /// <param name="message">The message to publish.</param>
    /// <param name="cancellationToken">Cancels the publication.</param>
    /// <exception cref="Exceptions.UnroutableMessageException">No queue is bound for the routing key.</exception>
    Task PublishAsync(
        OutgoingMessage message,
        CancellationToken cancellationToken);
}
