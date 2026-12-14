using System.Globalization;
using System.Text;

namespace Rotamo.Contracts.Events;

/// <summary>
/// The metadata of an integration event, carried in the AMQP headers while the body holds the payload.
/// </summary>
/// <param name="Id">The unique identifier of the message, used by the inbox to drop repeated messages.</param>
/// <param name="Type">The versioned event type, such as <c>ride.finished.v1</c>.</param>
/// <param name="Source">The service that published the event.</param>
/// <param name="Time">When the event happened.</param>
/// <param name="Subject">The identifier of the aggregate the event is about.</param>
/// <param name="CorrelationId">The identifier that ties together every message of one business operation.</param>
/// <param name="Traceparent">The W3C trace context of the publisher, when there is one.</param>
/// <param name="AggregateVersion">The version of the aggregate after the change.</param>
public sealed record EventEnvelope(
    Guid Id,
    string Type,
    string Source,
    DateTimeOffset Time,
    string Subject,
    string CorrelationId,
    string? Traceparent,
    long AggregateVersion)
{
    /// <summary>Writes the envelope as AMQP application headers.</summary>
    /// <returns>The headers, with every value as a string.</returns>
    public IDictionary<string, object?> ToHeaders()
    {
        var headers = new Dictionary<string, object?>
        {
            [EventHeaders.Id] = Id.ToString(),
            [EventHeaders.Type] = Type,
            [EventHeaders.Source] = Source,
            [EventHeaders.Time] = Time.ToString("O", CultureInfo.InvariantCulture),
            [EventHeaders.Subject] = Subject,
            [EventHeaders.CorrelationId] = CorrelationId,
            [EventHeaders.AggregateVersion] = AggregateVersion.ToString(CultureInfo.InvariantCulture),
        };

        if (Traceparent is not null)
            headers[EventHeaders.Traceparent] = Traceparent;

        return headers;
    }

    /// <summary>Reads an envelope from AMQP application headers. The broker may deliver text as bytes.</summary>
    /// <param name="headers">The headers of the received message.</param>
    /// <returns>The envelope.</returns>
    /// <exception cref="FormatException">A required header is missing or malformed.</exception>
    public static EventEnvelope FromHeaders(IReadOnlyDictionary<string, object?> headers)
    {
        ArgumentNullException.ThrowIfNull(headers);

        return new EventEnvelope(
            Guid.Parse(Required(headers, EventHeaders.Id), CultureInfo.InvariantCulture),
            Required(headers, EventHeaders.Type),
            Required(headers, EventHeaders.Source),
            DateTimeOffset.Parse(Required(headers, EventHeaders.Time), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
            Required(headers, EventHeaders.Subject),
            Required(headers, EventHeaders.CorrelationId),
            Optional(headers, EventHeaders.Traceparent),
            long.Parse(Required(headers, EventHeaders.AggregateVersion), CultureInfo.InvariantCulture));
    }

    private static string Required(
        IReadOnlyDictionary<string, object?> headers,
        string name) =>
        Optional(headers, name) ?? throw new FormatException($"The header '{name}' is missing.");

    private static string? Optional(
        IReadOnlyDictionary<string, object?> headers,
        string name) =>
        headers.TryGetValue(name, out var value)
            ? value switch
            {
                null => null,
                byte[] bytes => Encoding.UTF8.GetString(bytes),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture),
            }
            : null;
}
