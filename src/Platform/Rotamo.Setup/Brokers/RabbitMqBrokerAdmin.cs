using RabbitMQ.Client;
using Rotamo.Contracts.Topologies;
using Rotamo.Setup.Abstractions;

namespace Rotamo.Setup.Brokers;

/// <summary>Declares the topology over one RabbitMQ channel.</summary>
internal sealed class RabbitMqBrokerAdmin(IChannel channel) : IBrokerAdmin
{
    /// <inheritdoc />
    public Task DeclareExchangeAsync(
        string name,
        CancellationToken cancellationToken) =>
        channel.ExchangeDeclareAsync(name, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);

    /// <inheritdoc />
    public Task DeclareQueueAsync(
        QueueDefinition queue,
        CancellationToken cancellationToken)
    {
        var arguments = new Dictionary<string, object?> { ["x-queue-type"] = "quorum" };

        if (queue.SingleActiveConsumer)
            arguments["x-single-active-consumer"] = true;

        if (queue.MessageTtl is { } messageTtl)
            arguments["x-message-ttl"] = (int)messageTtl.TotalMilliseconds;

        if (queue.DeadLetterExchange is not null)
            arguments["x-dead-letter-exchange"] = queue.DeadLetterExchange;

        if (queue.DeadLetterRoutingKey is not null)
            arguments["x-dead-letter-routing-key"] = queue.DeadLetterRoutingKey;

        return channel.QueueDeclareAsync(
            queue.Name,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: arguments,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public Task BindAsync(
        string exchange,
        string queue,
        string routingKey,
        CancellationToken cancellationToken) =>
        channel.QueueBindAsync(queue, exchange, routingKey, cancellationToken: cancellationToken);
}
