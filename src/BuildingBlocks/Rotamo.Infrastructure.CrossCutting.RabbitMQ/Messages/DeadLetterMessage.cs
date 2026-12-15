using Rotamo.Contracts.Events;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

/// <summary>A message that will not be retried, handed to the service to park in its dead-letter table.</summary>
/// <param name="Queue">The queue the message came from.</param>
/// <param name="Envelope">The metadata, or <see langword="null"/> when the headers could not be read.</param>
/// <param name="Body">The payload as received.</param>
/// <param name="Error">Why the message failed.</param>
/// <param name="Attempt">How many times the message was already retried.</param>
public sealed record DeadLetterMessage(
    string Queue,
    EventEnvelope? Envelope,
    ReadOnlyMemory<byte> Body,
    string Error,
    int Attempt);
