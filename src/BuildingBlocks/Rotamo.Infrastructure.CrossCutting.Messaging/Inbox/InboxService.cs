using Microsoft.EntityFrameworkCore;
using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Messaging.Records;

namespace Rotamo.Infrastructure.CrossCutting.Messaging.Inbox;

/// <summary>Registers the messages a consumer handled, in the context of the unit of work.</summary>
/// <param name="dbContext">The context of the unit of work.</param>
/// <param name="timeProvider">The clock.</param>
internal sealed class InboxService(
    DbContext dbContext,
    TimeProvider timeProvider) : IInbox
{
    /// <inheritdoc />
    public async Task<bool> TryRegisterAsync(
        string consumer,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumer);

        var inboxMessages = dbContext.Set<InboxMessage>();
        var alreadyHandled = await inboxMessages.AnyAsync(
            inboxMessage => inboxMessage.Consumer == consumer && inboxMessage.MessageId == messageId,
            cancellationToken);

        if (alreadyHandled)
            return false;

        inboxMessages.Add(InboxMessage.Create(consumer, messageId, timeProvider.GetUtcNow()));

        return true;
    }
}
