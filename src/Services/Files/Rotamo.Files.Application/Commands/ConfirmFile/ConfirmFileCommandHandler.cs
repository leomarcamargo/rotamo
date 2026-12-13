using Mediator;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Dtos;
using Rotamo.Files.Application.Mappings;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Abstractions;
using Rotamo.Files.Domain.Entities;

namespace Rotamo.Files.Application.Commands.ConfirmFile;

/// <summary>Handles <see cref="ConfirmFileCommand"/>.</summary>
/// <param name="storedFileRepository">The file repository.</param>
/// <param name="folderPolicyService">Checks that the client may use the folder.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class ConfirmFileCommandHandler(
    IStoredFileRepository storedFileRepository,
    IFolderPolicyService folderPolicyService,
    TimeProvider timeProvider)
    : IRequestHandler<ConfirmFileCommand, FileDto>
{
    /// <inheritdoc />
    public async ValueTask<FileDto> Handle(
        ConfirmFileCommand request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var storedFile = await storedFileRepository.FindByIdAsync(request.FileId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(StoredFile), request.FileId);

        folderPolicyService.EnsureCanManage(storedFile.Folder, request.ClientId);

        storedFile.Confirm(timeProvider.GetUtcNow());
        await storedFileRepository.SaveChangesAsync(cancellationToken);

        return storedFile.ToDto();
    }
}
