using Mediator;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.DeleteAccount;

/// <summary>Handles <see cref="DeleteAccountCommand"/>.</summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="photoService">Deletes the photo blob.</param>
public sealed class DeleteAccountCommandHandler(
    IAccountRepository accountRepository,
    IPhotoService photoService)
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

        var photoBlobName = account.PhotoBlobName;
        accountRepository.Remove(account);
        await accountRepository.SaveChangesAsync(cancellationToken);

        // The photo goes only after the account is gone, so a failed save never leaves an account without its photo.
        await photoService.DeleteAsync(photoBlobName, cancellationToken);

        return Unit.Value;
    }
}
