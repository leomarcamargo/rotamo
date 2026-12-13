using Rotamo.Files.Application.Dtos;
using Rotamo.Files.Domain.Entities;

namespace Rotamo.Files.Application.Mappings;

/// <summary>Maps stored files to what the use cases return.</summary>
internal static class StoredFileMappingExtensions
{
    /// <summary>Maps a file to its metadata.</summary>
    /// <param name="storedFile">The file.</param>
    /// <returns>The DTO.</returns>
    public static FileDto ToDto(this StoredFile storedFile) =>
        new(
            storedFile.Id,
            storedFile.Folder,
            storedFile.OriginalName,
            storedFile.ContentType,
            storedFile.Size,
            storedFile.Sha256,
            storedFile.Status,
            storedFile.OwnerId,
            storedFile.UploadedBy,
            storedFile.CreatedAt,
            storedFile.ExpiresAt,
            storedFile.ConfirmedAt);
}
