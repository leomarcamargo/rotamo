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
/// <param name="accountStatusChangeRepository">The status history repository.</param>
/// <param name="accountFileService">Gets the signed URL of the photo.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class UnblockAccountCommandHandler(
    IAccountRepository accountRepository,
    IAccountStatusChangeRepository accountStatusChangeRepository,
    IAccountFileService accountFileService,
    TimeProvider timeProvider)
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

        // The account and its history entry are saved together, in one transaction.
        var statusChange = account.Unblock(request.OperatorId, timeProvider);
        accountStatusChangeRepository.Add(statusChange);
        await accountRepository.SaveChangesAsync(cancellationToken);

        var photoUrl = await accountFileService.GetUrlAsync(account.PhotoFileId, cancellationToken);
        return account.ToDto(photoUrl);
    }
}
