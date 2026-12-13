using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Application.Core.Pagination;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.ListAccountStatusChanges;

/// <summary>Handles <see cref="ListAccountStatusChangesQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="accountStatusChangeRepository">The status history repository.</param>
public sealed class ListAccountStatusChangesQueryHandler(
    IAccountRepository accountRepository,
    IAccountStatusChangeRepository accountStatusChangeRepository)
    : IRequestHandler<ListAccountStatusChangesQuery, PagedResult<AccountStatusChangeDto>>
{
    /// <inheritdoc />
    public async ValueTask<PagedResult<AccountStatusChangeDto>> Handle(
        ListAccountStatusChangesQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var accountExists = await accountRepository.ExistsAsync(request.AccountId, cancellationToken);
        if (!accountExists)
            throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var skip = (request.Page - 1) * request.PageSize;
        var (items, totalCount) = await accountStatusChangeRepository.ListByAccountAsync(
            request.AccountId,
            skip,
            request.PageSize,
            cancellationToken);

        return new PagedResult<AccountStatusChangeDto>(
            [.. items.Select(statusChange => statusChange.ToDto())],
            request.Page,
            request.PageSize,
            totalCount);
    }
}
