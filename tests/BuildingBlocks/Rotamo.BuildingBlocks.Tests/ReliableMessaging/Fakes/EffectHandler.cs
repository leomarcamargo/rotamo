using Rotamo.Application.Core.Messaging.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fakes;

/// <summary>
/// A handler as a service writes it: register in the inbox, apply the effect, save once. The inbox record and the
/// effect are committed together.
/// </summary>
internal sealed class EffectHandler(
    ReliableMessagingDbContext reliableMessagingDbContext,
    IInbox inbox,
    HandlerCounter handlerCounter) : IMessageHandler
{
    public async Task HandleAsync(
        IncomingMessage message,
        CancellationToken cancellationToken)
    {
        try
        {
            if (handlerCounter.FailPermanently)
                throw new PermanentMessageException("The message cannot be handled.");

            var firstDelivery = await inbox.TryRegisterAsync(message.Queue, message.Envelope.Id, cancellationToken);

            if (!firstDelivery)
                return;

            reliableMessagingDbContext.Effects.Add(new Effect(Guid.CreateVersion7(), message.Envelope.Id));
            await reliableMessagingDbContext.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            // Counted at the end, so a test that waits for a delivery sees its effect already saved.
            handlerCounter.Count();
        }
    }
}
