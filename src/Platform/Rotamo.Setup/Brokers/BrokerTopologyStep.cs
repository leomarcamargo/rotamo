using Microsoft.Extensions.Logging;
using Rotamo.Contracts.Topologies;
using Rotamo.Setup.Abstractions;

namespace Rotamo.Setup.Brokers;

/// <summary>Declares the exchanges, queues and bindings of the <see cref="TopologyCatalog"/> before any service starts.</summary>
/// <param name="topologyCatalog">The topology to declare.</param>
/// <param name="brokerSessionFactory">Opens the broker connection and gives access to the broker operations.</param>
/// <param name="logger">The logger.</param>
internal sealed partial class BrokerTopologyStep(
    TopologyCatalog topologyCatalog,
    Func<CancellationToken, Task<BrokerSession>> brokerSessionFactory,
    ILogger<BrokerTopologyStep> logger) : ISetupStep
{
    /// <inheritdoc />
    public string Name => "RabbitMQ topology";

    /// <inheritdoc />
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        // An empty catalog declares nothing, so the broker is not even contacted.
        if (topologyCatalog.Exchanges.Count == 0 && topologyCatalog.Queues.Count == 0 && topologyCatalog.Bindings.Count == 0)
        {
            LogEmpty(logger);
            return;
        }

        await using var brokerSession = await brokerSessionFactory(cancellationToken);
        var brokerAdmin = brokerSession.Admin;

        foreach (var exchange in topologyCatalog.Exchanges)
        {
            await brokerAdmin.DeclareExchangeAsync(exchange.Name, cancellationToken);
        }

        foreach (var queue in topologyCatalog.Queues)
        {
            await brokerAdmin.DeclareQueueAsync(queue, cancellationToken);
        }

        foreach (var binding in topologyCatalog.Bindings)
        {
            await brokerAdmin.BindAsync(binding.Exchange, binding.Queue, binding.RoutingKey, cancellationToken);
        }

        LogDeclared(logger, topologyCatalog.Exchanges.Count, topologyCatalog.Queues.Count, topologyCatalog.Bindings.Count);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The topology catalog is empty: nothing to declare.")]
    private static partial void LogEmpty(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Declared {Exchanges} exchanges, {Queues} queues and {Bindings} bindings.")]
    private static partial void LogDeclared(
        ILogger logger,
        int exchanges,
        int queues,
        int bindings);
}
