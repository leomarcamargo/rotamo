using Mediator;
using Rotamo.Rides.Application.Dtos;

namespace Rotamo.Rides.Application.Commands.StartRide;

/// <summary>Starts a ride on an available vehicle.</summary>
/// <param name="VehicleId">The vehicle to ride.</param>
/// <param name="AccountId">The account who uses the vehicle.</param>
public sealed record StartRideCommand(
    Guid VehicleId,
    Guid AccountId) : IRequest<RideDto>;
