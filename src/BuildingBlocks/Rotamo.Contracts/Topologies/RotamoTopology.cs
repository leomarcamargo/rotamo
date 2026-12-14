using Rotamo.Contracts.Events.Fleet;
using Rotamo.Contracts.Events.Rides;

namespace Rotamo.Contracts.Topologies;

/// <summary>The topology of Rotamo: the exchanges, the queues with their delay queues and the bindings.</summary>
public static class RotamoTopology
{
    private static readonly string[] _rideEventTypes =
    [
        RideRequested.Type,
        RideStarted.Type,
        RideFinished.Type,
        RideCancelled.Type,
        RideFailed.Type,
    ];

    // Fleet reacts to the requests and to how a ride ends; it does not need the start, which it caused.
    private static readonly string[] _fleetConsumedRideEventTypes =
    [
        RideRequested.Type,
        RideFailed.Type,
        RideCancelled.Type,
        RideFinished.Type,
    ];

    private static readonly string[] _fleetEventTypes =
    [
        VehicleUnlocked.Type,
        VehicleUnlockFailed.Type,
        VehicleStatusChanged.Type,
    ];

    /// <summary>Builds the catalog that <c>Rotamo.Setup</c> declares before any service starts.</summary>
    /// <returns>The catalog.</returns>
    public static TopologyCatalog Create()
    {
        var consumerQueues = new List<QueueDefinition>
        {
            new(QueueNames.FleetRidesEvents),
            // Rides must see the Fleet events of a ride in order, so one consumer is active at a time.
            new(QueueNames.RidesFleetEvents, SingleActiveConsumer: true),
            // Billing and Notifications do not exist yet: their queues keep the events until they do.
            new(QueueNames.BillingRidesEvents),
            new(QueueNames.NotificationsRidesEvents),
        };

        var queues = new List<QueueDefinition>(consumerQueues);

        foreach (var consumerQueue in consumerQueues)
        {
            foreach (var retryDelay in RetryDelay.Defaults)
            {
                // The default exchange routes by queue name, so an expired message returns to the original queue.
                queues.Add(new QueueDefinition(
                    retryDelay.QueueName(consumerQueue.Name),
                    MessageTtl: retryDelay.Delay,
                    DeadLetterExchange: string.Empty,
                    DeadLetterRoutingKey: consumerQueue.Name));
            }
        }

        var bindings = new List<BindingDefinition>();
        bindings.AddRange(Bind(ExchangeNames.Rides, QueueNames.FleetRidesEvents, _fleetConsumedRideEventTypes));
        bindings.AddRange(Bind(ExchangeNames.Fleet, QueueNames.RidesFleetEvents, _fleetEventTypes));
        bindings.AddRange(Bind(ExchangeNames.Rides, QueueNames.BillingRidesEvents, _rideEventTypes));
        bindings.AddRange(Bind(ExchangeNames.Rides, QueueNames.NotificationsRidesEvents, _rideEventTypes));

        return new TopologyCatalog(
            [new ExchangeDefinition(ExchangeNames.Rides), new ExchangeDefinition(ExchangeNames.Fleet)],
            queues,
            bindings);
    }

    private static IEnumerable<BindingDefinition> Bind(
        string exchange,
        string queue,
        IEnumerable<string> routingKeys) =>
        routingKeys.Select(routingKey => new BindingDefinition(exchange, queue, routingKey));
}
