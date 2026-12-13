using Mediator;
using Rotamo.Application.Core.Pagination;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Application.Mappings;
using Rotamo.Rides.Domain.Abstractions;

namespace Rotamo.Rides.Application.Queries.GetMyRides;

/// <summary>Handles <see cref="GetMyRidesQuery"/>.</summary>
/// <param name="rideRepository">The ride repository.</param>
public sealed class GetMyRidesQueryHandler(IRideRepository rideRepository)
    : IRequestHandler<GetMyRidesQuery, PagedResult<RideDto>>
{
    /// <inheritdoc />
    public async ValueTask<PagedResult<RideDto>> Handle(
        GetMyRidesQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (items, totalCount) = await rideRepository.ListByAccountAsync(
            request.AccountId,
            request.Status,
            (request.Page - 1) * request.PageSize,
            request.PageSize,
            cancellationToken);

        return new PagedResult<RideDto>(
            [.. items.Select(ride => ride.ToDto())],
            request.Page,
            request.PageSize,
            totalCount);
    }
}
