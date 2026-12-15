using System.Text;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Records;

/// <summary>
/// An event waiting to be published. It is written in the same transaction as the data that produced it. It is a
/// technical record, not a domain entity, and it never leaves this project.
/// </summary>
internal sealed class OutboxMessage
{
    /// <summary>The longest error text that is stored.</summary>
    public const int MaxErrorLength = 2000;

    // For EF Core.
    private OutboxMessage()
    {
    }

    /// <summary>Gets the identifier, which is the identifier of the envelope.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the exchange of the context that publishes the event.</summary>
    public string Exchange { get; private set; } = string.Empty;

    /// <summary>Gets the versioned event type, which is also the routing key.</summary>
    public string Type { get; private set; } = string.Empty;

    /// <summary>Gets the service that published the event.</summary>
    public string Source { get; private set; } = string.Empty;

    /// <summary>Gets when the event happened.</summary>
    public DateTimeOffset OccurredAt { get; private set; }

    /// <summary>Gets the identifier of the aggregate the event is about.</summary>
    public string Subject { get; private set; } = string.Empty;

    /// <summary>Gets the correlation identifier of the operation that produced the event.</summary>
    public string CorrelationId { get; private set; } = string.Empty;

    /// <summary>Gets the trace context of the operation, so the trace goes on through the broker.</summary>
    public string? Traceparent { get; private set; }

    /// <summary>Gets the version of the aggregate after the change.</summary>
    public long AggregateVersion { get; private set; }

    /// <summary>Gets the payload as JSON text.</summary>
    public string Body { get; private set; } = string.Empty;

    /// <summary>Gets when the record was written.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gets when the broker confirmed the event, or <see langword="null"/> while it is pending.</summary>
    public DateTimeOffset? PublishedAt { get; private set; }

    /// <summary>Gets how many times the publication failed.</summary>
    public int Attempts { get; private set; }

    /// <summary>Gets the error of the last failed publication.</summary>
    public string? LastError { get; private set; }

    /// <summary>Creates the record of a message.</summary>
    /// <param name="message">The message built by the outgoing message factory.</param>
    /// <param name="createdAt">The current time.</param>
    /// <returns>The pending record.</returns>
    public static OutboxMessage Create(
        OutgoingMessage message,
        DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(message);

        var envelope = message.Envelope;

        return new OutboxMessage
        {
            Id = envelope.Id,
            Exchange = message.Exchange,
            Type = envelope.Type,
            Source = envelope.Source,
            OccurredAt = envelope.Time,
            Subject = envelope.Subject,
            CorrelationId = envelope.CorrelationId,
            Traceparent = envelope.Traceparent,
            AggregateVersion = envelope.AggregateVersion,
            Body = Encoding.UTF8.GetString(message.Body.Span),
            CreatedAt = createdAt,
        };
    }

    /// <summary>Rebuilds the message that was stored.</summary>
    /// <returns>The message to publish.</returns>
    public OutgoingMessage ToOutgoingMessage()
    {
        var envelope = new EventEnvelope(
            Id,
            Type,
            Source,
            OccurredAt,
            Subject,
            CorrelationId,
            Traceparent,
            AggregateVersion);

        return new OutgoingMessage(Exchange, Type, envelope, Encoding.UTF8.GetBytes(Body));
    }

    /// <summary>Records that the broker confirmed the event.</summary>
    /// <param name="publishedAt">The current time.</param>
    public void MarkPublished(DateTimeOffset publishedAt)
    {
        PublishedAt = publishedAt;
        LastError = null;
    }

    /// <summary>Records a failed publication. The record stays pending.</summary>
    /// <param name="error">The error text.</param>
    public void RegisterFailure(string error)
    {
        ArgumentNullException.ThrowIfNull(error);

        Attempts++;
        LastError = error.Length <= MaxErrorLength ? error : error[..MaxErrorLength];
    }
}
