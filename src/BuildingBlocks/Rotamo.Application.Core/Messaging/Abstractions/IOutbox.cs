using Rotamo.Contracts.Events;

namespace Rotamo.Application.Core.Messaging.Abstractions;

/// <summary>
/// The transactional outbox. An event enqueued here is saved with the next <c>SaveChanges</c> of the unit of work, in
/// the same database transaction as the business data, and is published to the broker later (ADR 0031).
/// </summary>
public interface IOutbox
{
    /// <summary>
    /// Adds the event to the current unit of work. Nothing is sent and nothing is saved until the caller saves.
    /// </summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="payload">The event payload.</param>
    /// <param name="subject">The identifier of the aggregate the event is about.</param>
    /// <param name="aggregateVersion">The version of the aggregate after the change.</param>
    void Enqueue<TEvent>(
        TEvent payload,
        string subject,
        long aggregateVersion)
        where TEvent : IIntegrationEvent;
}
