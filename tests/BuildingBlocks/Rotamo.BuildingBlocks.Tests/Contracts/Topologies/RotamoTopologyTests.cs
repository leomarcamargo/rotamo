using Rotamo.Contracts.Events;
using Rotamo.Contracts.Events.Fleet;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Contracts.Topologies;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Contracts.Topologies;

public sealed class RotamoTopologyTests
{
    private static readonly string[] _consumerQueues =
    [
        QueueNames.FleetRidesEvents,
        QueueNames.RidesFleetEvents,
        QueueNames.BillingRidesEvents,
        QueueNames.NotificationsRidesEvents,
    ];

    [Fact]
    public void Create_ShouldDeclareOneTopicExchangePerContext()
    {
        var topologyCatalog = RotamoTopology.Create();

        topologyCatalog.Exchanges.Select(exchange => exchange.Name).ShouldBe(["rotamo.rides", "rotamo.fleet"]);
    }

    [Fact]
    public void Create_ShouldDeclareEveryQueueOnce()
    {
        var names = RotamoTopology.Create().Queues.Select(queue => queue.Name).ToList();

        names.ShouldBe(names.Distinct().ToList());
        names.Count.ShouldBe(_consumerQueues.Length * 4);
    }

    [Fact]
    public void Create_ShouldMakeOnlyTheFleetEventsQueueSingleActiveConsumer()
    {
        var singleActive = RotamoTopology.Create().Queues
            .Where(queue => queue.SingleActiveConsumer)
            .Select(queue => queue.Name);

        singleActive.ShouldBe([QueueNames.RidesFleetEvents]);
    }

    [Theory]
    [InlineData("fleet.rides-events", "10s", 10)]
    [InlineData("fleet.rides-events", "1m", 60)]
    [InlineData("rides.fleet-events", "5m", 300)]
    [InlineData("billing.rides-events", "10s", 10)]
    [InlineData("notifications.rides-events", "5m", 300)]
    public void Create_ShouldGiveEachQueueDelayQueuesThatReturnToIt(
        string queueName,
        string suffix,
        int seconds)
    {
        var queue = RotamoTopology.Create().Queues.Single(candidate => candidate.Name == $"{queueName}.retry.{suffix}");

        queue.MessageTtl.ShouldBe(TimeSpan.FromSeconds(seconds));
        queue.DeadLetterExchange.ShouldBe(string.Empty);
        queue.DeadLetterRoutingKey.ShouldBe(queueName);
    }

    [Fact]
    public void Create_ShouldBindEveryEventToItsRoutingKey()
    {
        var bindings = RotamoTopology.Create().Bindings;

        AssertRouted<RideRequested>(bindings, QueueNames.FleetRidesEvents, QueueNames.BillingRidesEvents);
        AssertRouted<RideFailed>(bindings, QueueNames.FleetRidesEvents, QueueNames.NotificationsRidesEvents);
        AssertRouted<RideCancelled>(bindings, QueueNames.FleetRidesEvents, QueueNames.NotificationsRidesEvents);
        AssertRouted<RideFinished>(bindings, QueueNames.FleetRidesEvents, QueueNames.BillingRidesEvents);
        AssertRouted<RideStarted>(bindings, QueueNames.BillingRidesEvents, QueueNames.NotificationsRidesEvents);
        AssertRouted<VehicleUnlocked>(bindings, QueueNames.RidesFleetEvents);
        AssertRouted<VehicleUnlockFailed>(bindings, QueueNames.RidesFleetEvents);
        AssertRouted<VehicleStatusChanged>(bindings, QueueNames.RidesFleetEvents);
    }

    [Fact]
    public void Create_ShouldNotBindAnythingToADelayQueue()
    {
        RotamoTopology.Create().Bindings.ShouldAllBe(binding => !binding.Queue.Contains(".retry."));
    }

    [Fact]
    public void Create_ShouldReturnTheSameCatalogEveryTime()
    {
        var first = RotamoTopology.Create();
        var second = RotamoTopology.Create();

        second.Exchanges.ShouldBe(first.Exchanges);
        second.Queues.ShouldBe(first.Queues);
        second.Bindings.ShouldBe(first.Bindings);
    }

    private static void AssertRouted<TEvent>(
        IReadOnlyList<BindingDefinition> bindings,
        params string[] queues)
        where TEvent : IIntegrationEvent
    {
        foreach (var queue in queues)
            bindings.ShouldContain(new BindingDefinition(TEvent.Exchange, queue, TEvent.Type));
    }
}
