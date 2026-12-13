using Mediator;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Application.Mappings;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Commands.UploadPhoto;

/// <summary>
/// Handles <see cref="UploadPhotoCommand"/>. The photo is sent to Files, which checks it and keeps it pending. It is
/// confirmed before the account points at it, so the account never refers to a file that is about to expire. If the
/// confirmation or the save fails, the new file is deleted, and if even that fails it expires by itself. The previous
/// photo goes only after the account points at the new one.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="filesClient">The client of the Files service.</param>
/// <param name="accountFileService">Gets the URL of the new photo and deletes the old file.</param>
public sealed class UploadPhotoCommandHandler(
    IAccountRepository accountRepository,
    IFilesClient filesClient,
    IAccountFileService accountFileService)
    : IRequestHandler<UploadPhotoCommand, AccountDto>
{
    /// <inheritdoc />
    public async ValueTask<AccountDto> Handle(
        UploadPhotoCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await accountRepository.FindByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Account), request.AccountId);

        var file = await filesClient.UploadAsync(
            FileFolders.ProfilePhotos,
            account.Id,
            request.FileName,
            request.Content,
            cancellationToken);

        Guid? previousFileId;

        try
        {
            await filesClient.ConfirmAsync(file.Id, cancellationToken);
            previousFileId = account.ReplacePhoto(file.Id);
            await accountRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await accountFileService.TryDeleteAsync(file.Id, CancellationToken.None);
            throw;
        }

        await accountFileService.TryDeleteAsync(previousFileId, cancellationToken);

        var photoUrl = await accountFileService.GetUrlAsync(file.Id, cancellationToken);
        return account.ToDto(photoUrl);
    }
}
