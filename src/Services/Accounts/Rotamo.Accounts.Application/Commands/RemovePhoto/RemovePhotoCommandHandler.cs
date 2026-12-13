using Mediator;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.RemovePhoto;

/// <summary>
/// Handles <see cref="RemovePhotoCommand"/>. The file is deleted in Files first, so a person who asks to remove the
/// photo never keeps it behind: when Files does not answer, the request is refused and nothing changes.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="filesClient">The client of the Files service.</param>
public sealed class RemovePhotoCommandHandler(
    IAccountRepository accountRepository,
    IFilesClient filesClient)
    : IRequestHandler<RemovePhotoCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        RemovePhotoCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var removedFileId = account.RemovePhoto();
        if (removedFileId is not null)
            await filesClient.DeleteAsync(removedFileId.Value, cancellationToken);

        await accountRepository.SaveChangesAsync(cancellationToken);

        return account.ToDto(photoUrl: null);
    }
}
