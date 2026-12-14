using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Application.Dtos;

/// <summary>A vehicle as returned by the use cases.</summary>
/// <param name="Id">The identifier.</param>
/// <param name="Plate">The license plate.</param>
/// <param name="Model">The model.</param>
/// <param name="Category">The class of the vehicle.</param>
/// <param name="EnergyType">What moves the vehicle.</param>
/// <param name="Status">The current status.</param>
/// <param name="PhotoUrl">
/// A short-lived signed URL of the photo. Only the routes that read a vehicle or change its photo fill it; it is also
/// <see langword="null"/> when the vehicle has no photo or Files does not answer.
/// </param>
public sealed record VehicleDto(
    Guid Id,
    string Plate,
    string Model,
    VehicleCategory Category,
    EnergyType EnergyType,
    VehicleStatus Status,
    Uri? PhotoUrl = null);
