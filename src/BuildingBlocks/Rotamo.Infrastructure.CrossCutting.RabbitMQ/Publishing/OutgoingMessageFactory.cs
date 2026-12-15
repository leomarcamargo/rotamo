using System.Diagnostics;
using Microsoft.Extensions.Options;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.Core.Correlations;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Options;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing;

/// <inheritdoc />
public sealed class OutgoingMessageFactory(
    IOptions<MessagingOptions> options,
    ICorrelationContext correlationContext,
    TimeProvider timeProvider) : IOutgoingMessageFactory
{
    /// <inheritdoc />
    public OutgoingMessage Create<TEvent>(
        TEvent payload,
        string subject,
        long aggregateVersion)
        where TEvent : IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);

        var source = options.Value.Source;

        if (string.IsNullOrWhiteSpace(source))
            throw new InvalidOperationException("MessagingOptions.Source is not set.");

        var activity = Activity.Current;
        var traceparent = activity?.IdFormat == ActivityIdFormat.W3C ? activity.Id : null;

        var envelope = new EventEnvelope(
            Guid.CreateVersion7(),
            TEvent.Type,
            source,
            timeProvider.GetUtcNow(),
            subject,
            correlationContext.CorrelationId,
            traceparent,
            aggregateVersion);

        return new OutgoingMessage(TEvent.Exchange, TEvent.Type, envelope, EventJson.Serialize(payload));
    }
}
