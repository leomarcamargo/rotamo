using Mediator;
using Rotamo.Rides.Application.Dtos;

namespace Rotamo.Rides.Application.Commands.StartRide;

/// <summary>Requests a ride on an available vehicle. The ride is pending until the vehicle is unlocked.</summary>
/// <param name="VehicleId">The vehicle to ride.</param>
/// <param name="AccountId">The account who uses the vehicle.</param>
public sealed record StartRideCommand(
    Guid VehicleId,
    Guid AccountId) : IRequest<RideDto>;
