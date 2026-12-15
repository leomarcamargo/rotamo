namespace Rotamo.Contracts.Events;

/// <summary>The names of the AMQP application headers that carry the envelope, after the CloudEvents AMQP binding.</summary>
public static class EventHeaders
{
    /// <summary>The unique identifier of the message.</summary>
    public const string Id = "cloudEvents:id";

    /// <summary>The versioned event type.</summary>
    public const string Type = "cloudEvents:type";

    /// <summary>The service that published the event.</summary>
    public const string Source = "cloudEvents:source";

    /// <summary>When the event happened, in ISO 8601.</summary>
    public const string Time = "cloudEvents:time";

    /// <summary>The identifier of the aggregate the event is about.</summary>
    public const string Subject = "cloudEvents:subject";

    /// <summary>The identifier that ties together every message of one business operation.</summary>
    public const string CorrelationId = "cloudEvents:correlationid";

    /// <summary>The W3C trace context of the publisher.</summary>
    public const string Traceparent = "cloudEvents:traceparent";

    /// <summary>The version of the aggregate after the change, used to ignore out-of-order messages.</summary>
    public const string AggregateVersion = "cloudEvents:aggregateversion";
}
