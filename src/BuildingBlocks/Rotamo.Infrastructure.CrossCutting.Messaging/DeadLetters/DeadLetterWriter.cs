using Microsoft.EntityFrameworkCore;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.DeadLetters;

/// <summary>
/// Parks a message in the <c>DeadLetters</c> table. When the database fails the exception goes up, so the consumer does
/// not acknowledge the message and it returns to its queue (ADR 0030).
/// </summary>
/// <param name="dbContext">The context of the service, in the scope of this call.</param>
/// <param name="timeProvider">The clock.</param>
internal sealed class DeadLetterWriter(
    DbContext dbContext,
    TimeProvider timeProvider) : IDeadLetterWriter
{
    /// <inheritdoc />
    public async Task WriteAsync(
        DeadLetterMessage message,
        CancellationToken cancellationToken)
    {
        var deadLetter = DeadLetter.Create(message, Guid.CreateVersion7(), timeProvider.GetUtcNow());

        dbContext.Set<DeadLetter>().Add(deadLetter);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
