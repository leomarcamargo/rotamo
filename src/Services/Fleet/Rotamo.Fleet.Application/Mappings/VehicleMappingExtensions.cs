using Rotamo.Fleet.Application.Dtos;
using Rotamo.Fleet.Domain.Entities;

namespace Rotamo.Fleet.Application.Mappings;

/// <summary>Maps vehicles to what the use cases return.</summary>
internal static class VehicleMappingExtensions
{
    /// <summary>Maps a vehicle.</summary>
    /// <param name="vehicle">The vehicle.</param>
    /// <param name="photoUrl">The signed URL of the photo, when it was asked for.</param>
    /// <returns>The DTO.</returns>
    public static VehicleDto ToDto(
        this Vehicle vehicle,
        Uri? photoUrl = null) =>
        new(vehicle.Id, vehicle.Plate, vehicle.Model, vehicle.Category, vehicle.EnergyType, vehicle.Status, photoUrl);
}
