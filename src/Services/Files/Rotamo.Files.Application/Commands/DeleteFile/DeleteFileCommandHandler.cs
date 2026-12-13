using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;

namespace Rotamo.Files.Application.Commands.DeleteFile;

/// <summary>
/// Handles <see cref="DeleteFileCommand"/>. The blob is deleted first: if the storage fails the record stays and the
/// caller may try again.
/// </summary>
/// <param name="storedFileRepository">The file repository.</param>
/// <param name="folderPolicyService">Checks that the client may use the folder.</param>
/// <param name="fileBlobService">Deletes the blob.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class DeleteFileCommandHandler(
    IStoredFileRepository storedFileRepository,
    IFolderPolicyService folderPolicyService,
    IFileBlobService fileBlobService,
    TimeProvider timeProvider)
    : IRequestHandler<DeleteFileCommand>
{
    /// <inheritdoc />
    public async ValueTask<Unit> Handle(
        DeleteFileCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var storedFile = await storedFileRepository.FindByIdAsync(request.FileId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(StoredFile), request.FileId);

        folderPolicyService.EnsureCanManage(storedFile.Folder, request.ClientId);

        if (storedFile.Status == FileStatus.Deleted)
            return Unit.Value;

        await fileBlobService.DeleteAsync(storedFile.Folder, storedFile.BlobName, cancellationToken);
        storedFile.MarkDeleted(timeProvider.GetUtcNow());
        await storedFileRepository.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
