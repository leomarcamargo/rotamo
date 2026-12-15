using Microsoft.EntityFrameworkCore;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Contracts.Events;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Publishing.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Outbox;

/// <summary>
/// Adds the event to the context of the service, so the caller's <c>SaveChanges</c> writes it together with the data.
/// </summary>
/// <param name="dbContext">The context of the unit of work.</param>
/// <param name="outgoingMessageFactory">Builds the envelope and the body.</param>
/// <param name="timeProvider">The clock.</param>
internal sealed class OutboxWriter(
    DbContext dbContext,
    IOutgoingMessageFactory outgoingMessageFactory,
    TimeProvider timeProvider) : IOutbox
{
    /// <inheritdoc />
    public void Enqueue<TEvent>(
        TEvent payload,
        string subject,
        long aggregateVersion)
        where TEvent : IIntegrationEvent
    {
        var outgoingMessage = outgoingMessageFactory.Create(payload, subject, aggregateVersion);
        var outboxMessage = OutboxMessage.Create(outgoingMessage, timeProvider.GetUtcNow());

        dbContext.Set<OutboxMessage>().Add(outboxMessage);
    }
}
