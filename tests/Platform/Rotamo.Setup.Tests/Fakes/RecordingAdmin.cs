using Rotamo.Contracts.Topologies;
using Rotamo.Setup.Abstractions;

namespace Rotamo.Setup.Tests.Fakes;

internal sealed class RecordingAdmin : IBrokerAdmin
{
    public List<string> Calls { get; } = [];

    public Task DeclareExchangeAsync(
        string name,
        CancellationToken cancellationToken)
    {
        Calls.Add($"exchange {name}");
        return Task.CompletedTask;
    }

    public Task DeclareQueueAsync(
        QueueDefinition queue,
        CancellationToken cancellationToken)
    {
        Calls.Add($"queue {queue.Name}");
        return Task.CompletedTask;
    }

    public Task BindAsync(
        string exchange,
        string queue,
        string routingKey,
        CancellationToken cancellationToken)
    {
        Calls.Add($"bind {exchange} {queue} {routingKey}");
        return Task.CompletedTask;
    }
}
