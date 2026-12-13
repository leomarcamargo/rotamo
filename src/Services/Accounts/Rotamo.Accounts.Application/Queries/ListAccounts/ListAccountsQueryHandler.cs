using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Application.Core.Pagination;

namespace Rotamo.Accounts.Application.Queries.ListAccounts;

/// <summary>Handles <see cref="ListAccountsQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="accountFileService">Gets the signed URLs of the photos in one call.</param>
public sealed class ListAccountsQueryHandler(
    IAccountRepository accountRepository,
    IAccountFileService accountFileService)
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

        // One call to Files signs the photos of the whole page.
        var photoUrls = await accountFileService.GetUrlsAsync(
            items.Select(account => account.PhotoFileId),
            cancellationToken);

        return new PagedResult<AccountDto>(
            [.. items.Select(account => account.ToDto(PhotoUrlOf(account, photoUrls)))],
            request.Page,
            request.PageSize,
            totalCount);
    }

    private static Uri? PhotoUrlOf(
        Account account,
        IReadOnlyDictionary<Guid, Uri> photoUrls) =>
        account.PhotoFileId is null ? null : photoUrls.GetValueOrDefault(account.PhotoFileId.Value);
}
