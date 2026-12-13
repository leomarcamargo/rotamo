using Rotamo.Files.Domain.Enums;

namespace Rotamo.Files.Application.Dtos;

/// <summary>The metadata of a stored file. It never carries an address: ask for a signed URL when one is needed.</summary>
/// <param name="Id">The file.</param>
/// <param name="Folder">The folder that holds it.</param>
/// <param name="OriginalName">The name the uploader gave it.</param>
/// <param name="ContentType">The media type detected from the bytes.</param>
/// <param name="Size">The size in bytes.</param>
/// <param name="Sha256">The SHA-256 hash of the content, in lower-case hexadecimal.</param>
/// <param name="Status">Where the file is in its life.</param>
/// <param name="OwnerId">The owner.</param>
/// <param name="UploadedBy">The client id of the uploading service.</param>
/// <param name="CreatedAt">When it was uploaded.</param>
/// <param name="ExpiresAt">When it expires, while it is pending.</param>
/// <param name="ConfirmedAt">When it was confirmed.</param>
public sealed record FileDto(
    Guid Id,
    string Folder,
    string OriginalName,
    string ContentType,
    long Size,
    string Sha256,
    FileStatus Status,
    Guid OwnerId,
    string UploadedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? ConfirmedAt);
