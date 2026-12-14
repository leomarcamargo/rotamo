namespace Rotamo.Backoffice.Constants;

/// <summary>What can move a vehicle, as the Fleet API names it.</summary>
public static class VehicleEnergyTypes
{
    /// <summary>All the energy types, in the order they are offered.</summary>
    public static readonly IReadOnlyList<string> All = ["Electric", "Combustion"];
}
