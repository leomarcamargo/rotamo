using Rotamo.Contracts.Events;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

/// <summary>A message ready to be published: where it goes, its envelope and its serialized payload.</summary>
/// <param name="Exchange">The exchange of the context that publishes the event.</param>
/// <param name="RoutingKey">The versioned event type.</param>
/// <param name="Envelope">The metadata, written to the AMQP headers.</param>
/// <param name="Body">The payload as UTF-8 JSON.</param>
public sealed record OutgoingMessage(
    string Exchange,
    string RoutingKey,
    EventEnvelope Envelope,
    ReadOnlyMemory<byte> Body);
