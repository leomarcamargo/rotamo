using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Fakes;

/// <summary>A scoped handler: each instance has its own id, so a test can tell whether a scope was reused.</summary>
public sealed class RecordingHandler(HandlerScript handlerScript) : IMessageHandler
{
    private readonly Guid _id = Guid.NewGuid();

    public Task HandleAsync(
        IncomingMessage message,
        CancellationToken cancellationToken)
    {
        handlerScript.Record(message, _id);

        var failure = handlerScript.Failure(message);

        return failure is null ? Task.CompletedTask : Task.FromException(failure);
    }
}
