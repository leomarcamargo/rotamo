using Mediator;
using Rotamo.Rides.Application.Dtos;

namespace Rotamo.Rides.Application.Queries.GetRideById;

/// <summary>Reads one ride.</summary>
/// <param name="Id">The ride identifier.</param>
/// <param name="AccountId">The account who owns the ride. A ride of another account is not found.</param>
public sealed record GetRideByIdQuery(
    Guid Id,
    Guid AccountId) : IRequest<RideDto>;
