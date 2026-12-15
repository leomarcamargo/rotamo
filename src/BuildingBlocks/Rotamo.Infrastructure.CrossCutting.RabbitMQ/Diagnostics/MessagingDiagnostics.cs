using System.Diagnostics;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Diagnostics;

/// <summary>The activity source of the publish and consume spans and the helpers to link them in one trace.</summary>
public static class MessagingDiagnostics
{
    /// <summary>The name to pass to <c>AddSource</c> so the spans are exported.</summary>
    public const string ActivitySourceName = "Rotamo.Messaging";

    internal static readonly ActivitySource Source = new(ActivitySourceName);

    /// <summary>Reads a W3C <c>traceparent</c> value.</summary>
    /// <param name="traceparent">The header value, or <see langword="null"/>.</param>
    /// <returns>The context, or <see langword="default"/> when the value is missing or malformed.</returns>
    public static ActivityContext ParseTraceparent(string? traceparent)
    {
        if (string.IsNullOrWhiteSpace(traceparent))
            return default;

        return ActivityContext.TryParse(traceparent, null, out var context) ? context : default;
    }

    internal static void Describe(
        Activity? activity,
        string destination,
        string routingKey,
        string operation,
        string? messageId)
    {
        if (activity is null)
            return;

        activity.SetTag("messaging.system", "rabbitmq");
        activity.SetTag("messaging.operation.type", operation);
        activity.SetTag("messaging.destination.name", destination);
        activity.SetTag("messaging.rabbitmq.destination.routing_key", routingKey);
        activity.SetTag("messaging.message.id", messageId);
    }

    internal static void Fail(
        Activity? activity,
        Exception exception)
    {
        activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
        activity?.AddException(exception);
    }
}
