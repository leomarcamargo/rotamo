using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using RabbitMQ.Client;
using Rotamo.Contracts.Events.Fleet;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Contracts.Topologies;
using Rotamo.Setup.Brokers;
using Rotamo.Setup.Tests.Fixtures;
using Shouldly;

namespace Rotamo.Setup.Tests.Brokers;

public sealed class BrokerTopologyIntegrationTests(RabbitMqFixture rabbitMqFixture) : IClassFixture<RabbitMqFixture>
{
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task RunAsync_WhenRunTwice_ShouldLeaveTheSameTopology()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        await RunSetupAsync(cancellationToken);
        var first = await ReadTopologyAsync(cancellationToken);
        await RunSetupAsync(cancellationToken);
        var second = await ReadTopologyAsync(cancellationToken);

        second.ShouldBe(first);
        var catalog = RotamoTopology.Create();
        first.Queues.Count.ShouldBe(catalog.Queues.Count);
        first.Bindings.Count.ShouldBe(catalog.Bindings.Count);
    }

    [Fact]
    public async Task RunAsync_ShouldDeclareQuorumQueuesWithTheirArguments()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await RunSetupAsync(cancellationToken);

        var queues = (await ReadQueuesAsync(cancellationToken))
            .ToDictionary(queue => queue.GetProperty("name").GetString()!);

        foreach (var queueDefinition in RotamoTopology.Create().Queues)
        {
            var queue = queues[queueDefinition.Name];
            queue.GetProperty("durable").GetBoolean().ShouldBeTrue();
            var arguments = queue.GetProperty("arguments");
            arguments.GetProperty("x-queue-type").GetString().ShouldBe("quorum");
            arguments.TryGetProperty("x-single-active-consumer", out _).ShouldBe(queueDefinition.SingleActiveConsumer);
        }

        var delayQueue = queues["fleet.rides-events.retry.1m"].GetProperty("arguments");
        delayQueue.GetProperty("x-message-ttl").GetInt32().ShouldBe(60_000);
        delayQueue.GetProperty("x-dead-letter-exchange").GetString().ShouldBe(string.Empty);
        delayQueue.GetProperty("x-dead-letter-routing-key").GetString().ShouldBe("fleet.rides-events");
    }

    [Fact]
    public async Task Publish_WhenAnEventIsPublished_ShouldReachEveryQueueBoundToItsRoutingKey()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await RunSetupAsync(cancellationToken);
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        var body = Encoding.UTF8.GetBytes(Guid.CreateVersion7().ToString());

        await channel.BasicPublishAsync(
            ExchangeNames.Rides,
            RideFinished.Type,
            mandatory: true,
            new BasicProperties(),
            body,
            cancellationToken);

        (await WaitForAsync(channel, QueueNames.FleetRidesEvents, body, cancellationToken)).ShouldBeTrue();
        (await WaitForAsync(channel, QueueNames.BillingRidesEvents, body, cancellationToken)).ShouldBeTrue();
        (await WaitForAsync(channel, QueueNames.NotificationsRidesEvents, body, cancellationToken)).ShouldBeTrue();
        // A single active consumer queue refuses basic.get, so its depth comes from a passive declare.
        var fleetEvents = await channel.QueueDeclarePassiveAsync(QueueNames.RidesFleetEvents, cancellationToken);
        fleetEvents.MessageCount.ShouldBe(0u);
    }

    [Fact]
    public async Task Publish_WhenAnEventIsNotBoundToAQueue_ShouldBeReturnedAsUnroutable()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await RunSetupAsync(cancellationToken);
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        var returned = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.BasicReturnAsync += (_, args) =>
        {
            returned.TrySetResult(args.RoutingKey);
            return Task.CompletedTask;
        };

        // A Fleet event published on the Rides exchange matches no binding.
        await channel.BasicPublishAsync(
            ExchangeNames.Rides,
            VehicleUnlocked.Type,
            mandatory: true,
            new BasicProperties(),
            Encoding.UTF8.GetBytes("unroutable"),
            cancellationToken);

        (await returned.Task.WaitAsync(_waitLimit, cancellationToken)).ShouldBe(VehicleUnlocked.Type);
    }

    [Fact]
    public async Task Publish_WhenAMessageIsSentToADelayQueue_ShouldReturnToTheOriginalQueueAfterTheDelay()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await RunSetupAsync(cancellationToken);
        await using var connection = await OpenConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        var body = Encoding.UTF8.GetBytes(Guid.CreateVersion7().ToString());

        // The default exchange routes by queue name, which is how a consumer sends a message to retry.
        await channel.BasicPublishAsync(
            string.Empty,
            "notifications.rides-events.retry.10s",
            mandatory: true,
            new BasicProperties(),
            body,
            cancellationToken);

        (await channel.BasicGetAsync(QueueNames.NotificationsRidesEvents, autoAck: true, cancellationToken: cancellationToken)).ShouldBeNull();
        (await WaitForAsync(channel, QueueNames.NotificationsRidesEvents, body, cancellationToken)).ShouldBeTrue();
    }

    private async Task RunSetupAsync(CancellationToken cancellationToken)
    {
        var brokerTopologyStep = new BrokerTopologyStep(
            RotamoTopology.Create(),
            OpenSessionAsync,
            NullLogger<BrokerTopologyStep>.Instance);

        await brokerTopologyStep.RunAsync(cancellationToken);
    }

    private async Task<BrokerSession> OpenSessionAsync(CancellationToken cancellationToken)
    {
        var connection = await OpenConnectionAsync(cancellationToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        return new BrokerSession(new RabbitMqBrokerAdmin(channel), new RabbitMqConnectionHandle(channel, connection));
    }

    private Task<IConnection> OpenConnectionAsync(CancellationToken cancellationToken) =>
        new ConnectionFactory { Uri = new Uri(rabbitMqFixture.ConnectionString) }.CreateConnectionAsync(cancellationToken);

    private async Task<TopologySnapshot> ReadTopologyAsync(CancellationToken cancellationToken)
    {
        var queues = (await ReadQueuesAsync(cancellationToken))
            .Select(queue => $"{queue.GetProperty("name").GetString()} {queue.GetProperty("arguments")}")
            .Order()
            .ToList();
        var bindings = (await ReadBindingsAsync(cancellationToken))
            .Select(binding => $"{binding.GetProperty("source").GetString()} {binding.GetProperty("destination").GetString()} {binding.GetProperty("routing_key").GetString()}")
            .Order()
            .ToList();

        return new TopologySnapshot(queues, bindings);
    }

    // The management API is fed asynchronously, so a list read right after the Setup can still miss entries: wait for
    // every entry of the catalog before using it.
    private Task<IReadOnlyList<JsonElement>> ReadQueuesAsync(CancellationToken cancellationToken)
    {
        var expected = RotamoTopology.Create().Queues.Count;

        return ReadUntilAsync("queues", queues => queues.Count == expected, cancellationToken);
    }

    private async Task<IReadOnlyList<JsonElement>> ReadBindingsAsync(CancellationToken cancellationToken)
    {
        var expected = RotamoTopology.Create().Bindings.Count;

        var bindings = await ReadUntilAsync(
            "bindings",
            candidates => candidates.Count(IsFromAnExchange) == expected,
            cancellationToken);

        return [.. bindings.Where(IsFromAnExchange)];
    }

    // Bindings of the default exchange have an empty source and belong to the broker, not to the catalog.
    private static bool IsFromAnExchange(JsonElement binding) => binding.GetProperty("source").GetString() != string.Empty;

    private async Task<IReadOnlyList<JsonElement>> ReadUntilAsync(
        string path,
        Func<IReadOnlyList<JsonElement>, bool> isComplete,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_waitLimit);

        while (true)
        {
            var elements = await rabbitMqFixture.GetListAsync(path, timeout.Token);

            if (isComplete(elements))
                return elements;

            await Task.Delay(TimeSpan.FromMilliseconds(250), timeout.Token);
        }
    }

    private static async Task<bool> WaitForAsync(
        IChannel channel,
        string queue,
        byte[] body,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_waitLimit);

        try
        {
            while (true)
            {
                var result = await channel.BasicGetAsync(queue, autoAck: true, cancellationToken: timeout.Token);

                if (result is not null && result.Body.Span.SequenceEqual(body))
                    return true;

                await Task.Delay(TimeSpan.FromMilliseconds(250), timeout.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
