using System.Diagnostics;
using RabbitMQ.Client;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Diagnostics;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing;

/// <summary>
/// Publishes events with a producer span. The span is a child of the trace context stored in the envelope, or of the
/// current activity when there is none, and its own context goes to the headers, so the consumer span follows it.
/// </summary>
internal sealed class RabbitMqEventPublisher(
    IConfirmedPublisher confirmedPublisher) : IEventPublisher
{
    /// <inheritdoc />
    public async Task PublishAsync(
        OutgoingMessage message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var parent = MessagingDiagnostics.ParseTraceparent(message.Envelope.Traceparent);

        using var activity = parent == default
            ? MessagingDiagnostics.Source.StartActivity($"{message.Exchange} publish", ActivityKind.Producer)
            : MessagingDiagnostics.Source.StartActivity($"{message.Exchange} publish", ActivityKind.Producer, parent);

        MessagingDiagnostics.Describe(
            activity,
            message.Exchange,
            message.RoutingKey,
            "publish",
            message.Envelope.Id.ToString());

        var traceparent = activity?.IdFormat == ActivityIdFormat.W3C ? activity.Id : message.Envelope.Traceparent;
        var envelope = message.Envelope with { Traceparent = traceparent };

        var properties = new BasicProperties
        {
            MessageId = envelope.Id.ToString(),
            CorrelationId = envelope.CorrelationId,
            Type = envelope.Type,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Timestamp = new AmqpTimestamp(envelope.Time.ToUnixTimeSeconds()),
            Headers = envelope.ToHeaders(),
        };

        try
        {
            await confirmedPublisher.PublishAsync(
                message.Exchange,
                message.RoutingKey,
                properties,
                message.Body,
                cancellationToken);
        }
        catch (Exception exception)
        {
            MessagingDiagnostics.Fail(activity, exception);
            throw;
        }
    }
}
