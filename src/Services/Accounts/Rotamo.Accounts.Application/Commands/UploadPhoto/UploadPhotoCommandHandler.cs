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
/// confirmation or the save fails, the new file is deleted. The previous photo is queued for deletion in the same save
/// that makes the account point at the new one, and it is deleted right after; if Files does not answer, a job retries.
/// </summary>
/// <param name="accountRepository">The account repository.</param>
/// <param name="fileDeletionRepository">The files that wait to be deleted in Files.</param>
/// <param name="filesClient">The client of the Files service.</param>
/// <param name="accountFileService">Gets the URL of the new photo and deletes the old file.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class UploadPhotoCommandHandler(
    IAccountRepository accountRepository,
    IFileDeletionRepository fileDeletionRepository,
    IFilesClient filesClient,
    IAccountFileService accountFileService,
    TimeProvider timeProvider)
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

            if (previousFileId is not null)
                fileDeletionRepository.Add(FileDeletion.Request(previousFileId.Value, timeProvider));

            await accountRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await accountFileService.TryDeleteAsync(file.Id, CancellationToken.None);
            throw;
        }

        await DeletePreviousAsync(previousFileId, cancellationToken);

        var photoUrl = await accountFileService.GetUrlAsync(file.Id, cancellationToken);
        return account.ToDto(photoUrl);
    }

    // The entry stays in the queue unless Files confirmed the delete, so the job picks up what is left.
    private async Task DeletePreviousAsync(
        Guid? previousFileId,
        CancellationToken cancellationToken)
    {
        if (previousFileId is null)
            return;

        var deleted = await accountFileService.TryDeleteAsync(previousFileId, cancellationToken);
        if (deleted)
            await fileDeletionRepository.RemoveAsync(previousFileId.Value, cancellationToken);
    }
}
