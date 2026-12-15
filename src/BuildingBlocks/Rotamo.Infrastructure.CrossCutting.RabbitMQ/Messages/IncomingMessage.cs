using Rotamo.Contracts.Events;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

/// <summary>A message delivered to a consumer.</summary>
/// <param name="Envelope">The metadata read from the AMQP headers.</param>
/// <param name="Body">The payload as UTF-8 JSON.</param>
/// <param name="Queue">The queue the consumer reads.</param>
/// <param name="Attempt">How many times the message was already retried, zero on the first delivery.</param>
public sealed record IncomingMessage(
    EventEnvelope Envelope,
    ReadOnlyMemory<byte> Body,
    string Queue,
    int Attempt);
