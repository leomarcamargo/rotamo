using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Records;

/// <summary>
/// A message that will not be retried. It keeps the body exactly as received, so an operator can replay it after the
/// cause is fixed. The envelope fields are empty when the headers could not be read.
/// </summary>
internal sealed class DeadLetter
{
    /// <summary>The longest error text that is stored.</summary>
    public const int MaxErrorLength = 4000;

    // For EF Core.
    private DeadLetter()
    {
    }

    /// <summary>Gets the identifier of the dead letter.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the queue the message came from.</summary>
    public string Queue { get; private set; } = string.Empty;

    /// <summary>Gets the identifier of the message, when the envelope was readable.</summary>
    public Guid? MessageId { get; private set; }

    /// <summary>Gets the versioned event type.</summary>
    public string? Type { get; private set; }

    /// <summary>Gets the service that published the event.</summary>
    public string? Source { get; private set; }

    /// <summary>Gets when the event happened.</summary>
    public DateTimeOffset? OccurredAt { get; private set; }

    /// <summary>Gets the identifier of the aggregate the event is about.</summary>
    public string? Subject { get; private set; }

    /// <summary>Gets the correlation identifier.</summary>
    public string? CorrelationId { get; private set; }

    /// <summary>Gets the trace context of the publisher.</summary>
    public string? Traceparent { get; private set; }

    /// <summary>Gets the version of the aggregate after the change.</summary>
    public long? AggregateVersion { get; private set; }

    /// <summary>Gets the payload as received.</summary>
    public byte[] Body { get; private set; } = [];

    /// <summary>Gets why the message failed.</summary>
    public string Error { get; private set; } = string.Empty;

    /// <summary>Gets how many times the message was retried before it was parked.</summary>
    public int Attempt { get; private set; }

    /// <summary>Gets when the message was parked.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Creates the record of a parked message.</summary>
    /// <param name="message">The message and why it failed.</param>
    /// <param name="id">The identifier of the dead letter.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The record.</returns>
    public static DeadLetter Create(
        DeadLetterMessage message,
        Guid id,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(message);

        var envelope = message.Envelope;
        var error = message.Error.Length <= MaxErrorLength ? message.Error : message.Error[..MaxErrorLength];

        return new DeadLetter
        {
            Id = id,
            Queue = message.Queue,
            MessageId = envelope?.Id,
            Type = envelope?.Type,
            Source = envelope?.Source,
            OccurredAt = envelope?.Time,
            Subject = envelope?.Subject,
            CorrelationId = envelope?.CorrelationId,
            Traceparent = envelope?.Traceparent,
            AggregateVersion = envelope?.AggregateVersion,
            Body = message.Body.ToArray(),
            Error = error,
            Attempt = message.Attempt,
            CreatedAt = createdAt,
        };
    }
}
