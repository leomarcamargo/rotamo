using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Queries.GetAccountById;

/// <summary>Handles <see cref="GetAccountByIdQuery"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="accountFileService">Gets the signed URL of the photo.</param>
public sealed class GetAccountByIdQueryHandler(
    IAccountRepository accountRepository,
    IAccountFileService accountFileService)
    : IRequestHandler<GetAccountByIdQuery, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        GetAccountByIdQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var photoUrl = await accountFileService.GetUrlAsync(account.PhotoFileId, cancellationToken);
        return account.ToDto(photoUrl);
    }
}
