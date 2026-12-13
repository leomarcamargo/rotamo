using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Application.Core.Pagination;

namespace Rotamo.Accounts.Application.Queries.ListAccounts;

/// <summary>Lists one page of accounts, the most recent first, for an operator.</summary>
/// <param name="Status">Only this status, when given.</param>
/// <param name="Page">The page number, starting at 1.</param>
/// <param name="PageSize">How many accounts a page holds.</param>
public sealed record ListAccountsQuery(
    AccountStatus? Status,
    int Page,
    int PageSize) : IRequest<PagedResult<AccountDto>>;
