namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;

/// <summary>
/// The broker returned a message because no queue is bound for its routing key. It is a configuration error: the
/// topology is not declared, or the event type has no binding.
/// </summary>
public sealed class UnroutableMessageException(
    string exchange,
    string routingKey,
    string replyText) : Exception(
        $"The message with routing key '{routingKey}' was not routed by exchange '{exchange}': {replyText}")
{
    /// <summary>Gets the exchange the message was published to.</summary>
    public string Exchange { get; } = exchange;

    /// <summary>Gets the routing key of the message.</summary>
    public string RoutingKey { get; } = routingKey;
}
