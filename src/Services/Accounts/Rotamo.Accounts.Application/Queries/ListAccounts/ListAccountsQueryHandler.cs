using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Application.Core.Pagination;

namespace Rotamo.Accounts.Application.Queries.ListAccounts;

/// <summary>Handles <see cref="ListAccountsQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="photoService">Creates the signed URL of each photo.</param>
public sealed class ListAccountsQueryHandler(
    IAccountRepository accountRepository,
    IPhotoService photoService)
    : IRequestHandler<ListAccountsQuery, PagedResult<AccountDto>>
{
    /// <inheritdoc />
    public async ValueTask<PagedResult<AccountDto>> Handle(
        ListAccountsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var (items, totalCount) = await accountRepository.ListAsync(
            request.Status,
            (request.Page - 1) * request.PageSize,
            request.PageSize,
            cancellationToken);

        return new PagedResult<AccountDto>(
            [.. items.Select(account => account.ToDto(photoService.CreateUrl(account.PhotoBlobName)))],
            request.Page,
            request.PageSize,
            totalCount);
    }
}
