namespace Rotamo.Backoffice.ApiClients.Models;

/// <summary>The registration data of a vehicle, sent to create or change one.</summary>
/// <param name="Plate">The license plate.</param>
/// <param name="Model">The model.</param>
/// <param name="Category">The class of the vehicle.</param>
/// <param name="EnergyType">What moves the vehicle.</param>
public sealed record VehicleRequest(
    string Plate,
    string Model,
    string Category,
    string EnergyType);
