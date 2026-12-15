using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Contracts.Events;

namespace Rotamo.Rides.TestSupport.Fakes;

/// <summary>An outbox that keeps the events it receives, in order, so a test can read them.</summary>
public sealed class FakeOutbox : IOutbox
{
    /// <summary>Gets the events enqueued, in order.</summary>
    public List<(object Payload, string Subject, long AggregateVersion)> Enqueued { get; } = [];

    public void Enqueue<TEvent>(
        TEvent payload,
        string subject,
        long aggregateVersion)
        where TEvent : IIntegrationEvent =>
        Enqueued.Add((payload, subject, aggregateVersion));
}
