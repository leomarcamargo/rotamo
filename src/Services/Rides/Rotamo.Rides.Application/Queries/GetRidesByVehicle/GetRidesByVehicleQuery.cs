using Mediator;
using Rotamo.Rides.Application.Dtos;

namespace Rotamo.Rides.Application.Queries.GetRidesByVehicle;

/// <summary>Lists the rides of one account on a vehicle, the most recent first.</summary>
/// <param name="VehicleId">The vehicle identifier.</param>
/// <param name="AccountId">The account whose rides are listed.</param>
public sealed record GetRidesByVehicleQuery(
    Guid VehicleId,
    Guid AccountId) : IRequest<IReadOnlyList<RideDto>>;
