using Mediator;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Abstractions;

namespace Rotamo.Files.Application.Commands.DeleteFilesByOwner;

/// <summary>
/// Handles <see cref="DeleteFilesByOwnerCommand"/>. Each file is saved as deleted right after its blob is, so a failure
/// midway leaves no record that points at a blob that is gone, and the same call can be repeated.
/// </summary>
/// <param name="storedFileRepository">The file repository.</param>
/// <param name="folderPolicyService">Checks that the client may use the folder.</param>
/// <param name="fileBlobService">Deletes the blobs.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class DeleteFilesByOwnerCommandHandler(
    IStoredFileRepository storedFileRepository,
    IFolderPolicyService folderPolicyService,
    IFileBlobService fileBlobService,
    TimeProvider timeProvider)
    : IRequestHandler<DeleteFilesByOwnerCommand>
{
    /// <inheritdoc />
    public async ValueTask<Unit> Handle(
        DeleteFilesByOwnerCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        folderPolicyService.EnsureCanManage(request.Folder, request.ClientId);

        var storedFiles = await storedFileRepository.ListLiveByOwnerAsync(request.OwnerId, request.Folder, cancellationToken);
        var now = timeProvider.GetUtcNow();

        foreach (var storedFile in storedFiles)
        {
            await fileBlobService.DeleteAsync(storedFile.Folder, storedFile.BlobName, cancellationToken);
            storedFile.MarkDeleted(now);
            await storedFileRepository.SaveChangesAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
