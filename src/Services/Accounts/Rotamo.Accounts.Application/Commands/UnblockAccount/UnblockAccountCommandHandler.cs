using Mediator;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.UnblockAccount;

/// <summary>Handles <see cref="UnblockAccountCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="photoService">Creates the signed URL of the photo.</param>
public sealed class UnblockAccountCommandHandler(
    IAccountRepository accountRepository,
    IPhotoService photoService)
    : IRequestHandler<UnblockAccountCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        UnblockAccountCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        account.Unblock();
        await accountRepository.SaveChangesAsync(cancellationToken);

        return account.ToDto(photoService.CreateUrl(account.PhotoBlobName));
    }
}
