using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Application.Core.Pagination;

namespace Rotamo.Accounts.Application.Queries.ListAccountStatusChanges;

/// <summary>Lists one page of the status history of an account, the most recent first, for an operator.</summary>
/// <param name="AccountId">The account.</param>
/// <param name="Page">The page number, starting at 1.</param>
/// <param name="PageSize">How many entries a page holds.</param>
public sealed record ListAccountStatusChangesQuery(
    Guid AccountId,
    int Page,
    int PageSize) : IRequest<PagedResult<AccountStatusChangeDto>>;
