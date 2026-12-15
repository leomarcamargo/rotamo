using RabbitMQ.Client;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

/// <summary>Publishes over a channel with publisher confirms and the <c>mandatory</c> flag.</summary>
internal interface IConfirmedPublisher
{
    /// <summary>Publishes and waits for the broker confirmation.</summary>
    /// <param name="exchange">The exchange, empty for the default exchange.</param>
    /// <param name="routingKey">The routing key.</param>
    /// <param name="properties">The AMQP properties.</param>
    /// <param name="body">The body.</param>
    /// <param name="cancellationToken">Cancels the publication.</param>
    /// <exception cref="Exceptions.UnroutableMessageException">The broker returned the message.</exception>
    Task PublishAsync(
        string exchange,
        string routingKey,
        BasicProperties properties,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken);
}
