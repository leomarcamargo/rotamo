using Mediator;
using Rotamo.Application.Core.Pagination;
using Rotamo.Rides.Application.Dtos;
using Rotamo.Rides.Domain.Enums;

namespace Rotamo.Rides.Application.Queries.GetMyRides;

/// <summary>Lists one page of the rides of an account, the most recent first.</summary>
/// <param name="AccountId">The account whose rides are listed.</param>
/// <param name="Status">Only this status, when given.</param>
/// <param name="Page">The page number, starting at 1.</param>
/// <param name="PageSize">How many rides a page holds.</param>
public sealed record GetMyRidesQuery(
    Guid AccountId,
    RideStatus? Status,
    int Page,
    int PageSize) : IRequest<PagedResult<RideDto>>;
