using Mediator;
using Microsoft.Extensions.Options;
using Rotamo.Files.Application.Dtos;
using Rotamo.Files.Application.Options;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Domain.Enums;

namespace Rotamo.Files.Application.Queries.GetFileUrls;

/// <summary>
/// Handles <see cref="GetFileUrlsQuery"/>. A file that does not exist, is deleted or is in a folder the client may not
/// use is left out of the answer, so the answer does not tell whether a file of another service exists.
/// </summary>
/// <param name="storedFileRepository">The file repository.</param>
/// <param name="folderPolicyService">Checks which folders the client may use.</param>
/// <param name="fileBlobService">Creates the signed URLs.</param>
/// <param name="filesOptions">The settings.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class GetFileUrlsQueryHandler(
    IStoredFileRepository storedFileRepository,
    IFolderPolicyService folderPolicyService,
    IFileBlobService fileBlobService,
    IOptions<FilesOptions> filesOptions,
    TimeProvider timeProvider)
    : IRequestHandler<GetFileUrlsQuery, IReadOnlyList<FileUrlDto>>
{
    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<FileUrlDto>> Handle(
        GetFileUrlsQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var fileIds = request.FileIds.Distinct().ToList();
        var storedFiles = await storedFileRepository.ListByIdsAsync(fileIds, cancellationToken);
        var expiresAt = timeProvider.GetUtcNow() + filesOptions.Value.UrlValidity;

        return
        [
            .. storedFiles
                .Where(storedFile => storedFile.Status != FileStatus.Deleted)
                .Where(storedFile => folderPolicyService.CanManage(storedFile.Folder, request.ClientId))
                .Select(storedFile => new FileUrlDto(
                    storedFile.Id,
                    fileBlobService.CreateReadUrl(storedFile.Folder, storedFile.BlobName),
                    expiresAt)),
        ];
    }
}
