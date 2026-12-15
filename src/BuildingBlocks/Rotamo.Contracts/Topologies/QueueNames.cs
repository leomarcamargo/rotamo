namespace Rotamo.Contracts.Topologies;

/// <summary>The names of the queues, one per consumer: <c>&lt;consumer&gt;.&lt;publisher&gt;-events</c>.</summary>
public static class QueueNames
{
    /// <summary>The ride events consumed by Fleet.</summary>
    public const string FleetRidesEvents = "fleet.rides-events";

    /// <summary>The Fleet events consumed by Rides.</summary>
    public const string RidesFleetEvents = "rides.fleet-events";

    /// <summary>The ride events consumed by Billing.</summary>
    public const string BillingRidesEvents = "billing.rides-events";

    /// <summary>The ride events consumed by Notifications.</summary>
    public const string NotificationsRidesEvents = "notifications.rides-events";
}
