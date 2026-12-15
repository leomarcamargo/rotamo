using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Rotamo.BuildingBlocks.Tests.Messaging.Fakes;
using Rotamo.Contracts.Topologies;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Consuming.Abstractions;
using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Extensions;
using Rotamo.Testing.Containers;
using Testcontainers.RabbitMq;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Fixtures;

/// <summary>Starts one RabbitMQ container with the Rotamo topology declared. Requires Docker.</summary>
public sealed class MessagingFixture : IAsyncLifetime
{
    private RabbitMqContainer? _rabbitMqContainer;
    private IConnection? _connection;

    /// <summary>Gets the connection every test shares.</summary>
    public IConnection Connection => _connection!;

    public async ValueTask InitializeAsync()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        _rabbitMqContainer = await RabbitMqContainers.StartAsync(cancellationToken);

        var connectionFactory = new ConnectionFactory { Uri = new Uri(_rabbitMqContainer.GetConnectionString()) };
        _connection = await connectionFactory.CreateConnectionAsync(cancellationToken);

        await DeclareTopologyAsync(cancellationToken);
    }

    /// <summary>Removes every message left by a previous test.</summary>
    /// <param name="cancellationToken">Cancels the purge.</param>
    public async Task PurgeAsync(CancellationToken cancellationToken)
    {
        await using var channel = await Connection.CreateChannelAsync(cancellationToken: cancellationToken);

        foreach (var queue in RotamoTopology.Create().Queues)
            await channel.QueuePurgeAsync(queue.Name, cancellationToken);
    }

    /// <summary>Builds a service provider with the publisher and a consumer of <paramref name="queue"/>, and starts it.</summary>
    /// <param name="queue">The queue to consume.</param>
    /// <param name="handlerScript">What the handler records and how it fails.</param>
    /// <param name="deadLetterWriter">Where parked messages go.</param>
    /// <param name="cancellationToken">Cancels the start.</param>
    /// <returns>The running service, which the test disposes.</returns>
    public async Task<RunningService> StartServiceAsync(
        string queue,
        HandlerScript handlerScript,
        RecordingDeadLetterWriter deadLetterWriter,
        CancellationToken cancellationToken)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddDebug());
        services.AddSingleton(Connection);
        services.AddSingleton(handlerScript);
        services.AddSingleton<IDeadLetterWriter>(deadLetterWriter);
        services.AddRabbitMqMessaging(options => options.Source = "tests");
        services.AddRabbitMqConsumer<RecordingHandler>(queue);

        var serviceProvider = services.BuildServiceProvider();

        foreach (var hostedService in serviceProvider.GetServices<IHostedService>())
            await hostedService.StartAsync(cancellationToken);

        return new RunningService(serviceProvider);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();

        if (_rabbitMqContainer is not null)
            await _rabbitMqContainer.DisposeAsync();
    }

    private async Task DeclareTopologyAsync(CancellationToken cancellationToken)
    {
        var catalog = RotamoTopology.Create();
        await using var channel = await Connection.CreateChannelAsync(cancellationToken: cancellationToken);

        foreach (var exchange in catalog.Exchanges)
            await channel.ExchangeDeclareAsync(exchange.Name, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);

        foreach (var queue in catalog.Queues)
        {
            var arguments = new Dictionary<string, object?> { ["x-queue-type"] = "quorum" };

            if (queue.SingleActiveConsumer)
                arguments["x-single-active-consumer"] = true;

            if (queue.MessageTtl is { } messageTtl)
                arguments["x-message-ttl"] = (int)messageTtl.TotalMilliseconds;

            if (queue.DeadLetterExchange is not null)
                arguments["x-dead-letter-exchange"] = queue.DeadLetterExchange;

            if (queue.DeadLetterRoutingKey is not null)
                arguments["x-dead-letter-routing-key"] = queue.DeadLetterRoutingKey;

            await channel.QueueDeclareAsync(queue.Name, durable: true, exclusive: false, autoDelete: false, arguments, cancellationToken: cancellationToken);
        }

        foreach (var binding in catalog.Bindings)
            await channel.QueueBindAsync(binding.Queue, binding.Exchange, binding.RoutingKey, cancellationToken: cancellationToken);
    }
}
