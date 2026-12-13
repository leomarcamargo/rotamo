using Mediator;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.DeleteAccount;

/// <summary>
/// Handles <see cref="DeleteAccountCommand"/>. The files of the account are deleted in Files first (LGPD). When Files
/// does not answer, the account stays and the person can try again, so no file of a deleted account is left behind.
/// The documents of the account are removed with it; the status history is kept.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="filesClient">The client of the Files service.</param>
public sealed class DeleteAccountCommandHandler(
    IAccountRepository accountRepository,
    IFilesClient filesClient)
    : IRequestHandler<DeleteAccountCommand>
{
    /// <inheritdoc />
    public async ValueTask<Unit> Handle(
        DeleteAccountCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        account.EnsureCanBeDeleted();

        await filesClient.DeleteByOwnerAsync(account.Id, FileFolders.ProfilePhotos, cancellationToken);
        await filesClient.DeleteByOwnerAsync(account.Id, FileFolders.DriverLicenses, cancellationToken);

        accountRepository.Remove(account);
        await accountRepository.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
