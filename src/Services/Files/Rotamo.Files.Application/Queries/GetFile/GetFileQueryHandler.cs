using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Dtos;
using Rotamo.Files.Application.Mappings;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;

namespace Rotamo.Files.Application.Queries.GetFile;

/// <summary>Handles <see cref="GetFileQuery"/>. A deleted file is reported as not found.</summary>
/// <param name="storedFileRepository">The file repository.</param>
/// <param name="folderPolicyService">Checks that the client may use the folder.</param>
public sealed class GetFileQueryHandler(
    IStoredFileRepository storedFileRepository,
    IFolderPolicyService folderPolicyService)
    : IRequestHandler<GetFileQuery, FileDto>
{
    /// <inheritdoc />
    public async ValueTask<FileDto> Handle(
        GetFileQuery request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var storedFile = await storedFileRepository.GetByIdAsync(request.FileId, cancellationToken);

        if (storedFile is null || storedFile.Status == FileStatus.Deleted)
            throw new EntityNotFoundException(nameof(StoredFile), request.FileId);

        folderPolicyService.EnsureCanManage(storedFile.Folder, request.ClientId);

        return storedFile.ToDto();
    }
}
