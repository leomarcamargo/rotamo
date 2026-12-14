namespace Rotamo.Contracts.Topologies;

/// <summary>The names of the exchanges, one per bounded context.</summary>
public static class ExchangeNames
{
    /// <summary>The exchange of the events published by the Rides service.</summary>
    public const string Rides = "rotamo.rides";

    /// <summary>The exchange of the events published by the Fleet service.</summary>
    public const string Fleet = "rotamo.fleet";
}
