using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

/// <summary>Builds the message of an integration event with its envelope.</summary>
public interface IOutgoingMessageFactory
{
    /// <summary>
    /// Serializes the payload and fills the envelope: a new id, the service as source, the current time, the current
    /// correlation id and the trace context of the current activity.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="payload">The event payload.</param>
    /// <param name="subject">The identifier of the aggregate the event is about.</param>
    /// <param name="aggregateVersion">The version of the aggregate after the change.</param>
    /// <returns>The message, ready for <see cref="IEventPublisher"/> or for the outbox.</returns>
    OutgoingMessage Create<TEvent>(
        TEvent payload,
        string subject,
        long aggregateVersion)
        where TEvent : IIntegrationEvent;
}
