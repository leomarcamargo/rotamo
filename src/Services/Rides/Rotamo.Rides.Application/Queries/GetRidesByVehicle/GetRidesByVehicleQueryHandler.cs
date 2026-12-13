using Mediator;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Domain.Abstractions;

namespace Rotamo.Rides.Application.Queries.GetRidesByVehicle;

/// <summary>Handles <see cref="GetRidesByVehicleQuery"/>.</summary>
/// <param name="rideRepository">The ride repository.</param>
public sealed class GetRidesByVehicleQueryHandler(IRideRepository rideRepository)
    : IRequestHandler<GetRidesByVehicleQuery, IReadOnlyList<RideDto>>
{
    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<RideDto>> Handle(
        GetRidesByVehicleQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var found = await rideRepository.GetByVehicleIdAsync(request.VehicleId, request.AccountId, cancellationToken);
        return [.. found.Select(ride => ride.ToDto())];
    }
}
