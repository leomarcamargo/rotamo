using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;

namespace Rotamo.Rides.Application.Queries.GetRideById;

/// <summary>Handles <see cref="GetRideByIdQuery"/>.</summary>
/// <param name="rideRepository">The ride repository.</param>
public sealed class GetRideByIdQueryHandler(IRideRepository rideRepository)
    : IRequestHandler<GetRideByIdQuery, RideDto>
{
    /// <inheritdoc />
    public async ValueTask<RideDto> Handle(
        GetRideByIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ride = await rideRepository.GetByIdAsync(request.Id, request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Ride), request.Id);

        return ride.ToDto();
    }
}
