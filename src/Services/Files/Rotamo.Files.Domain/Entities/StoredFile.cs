using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Domain.Enums;

namespace Rotamo.Files.Domain.Entities;

/// <summary>
/// The record of one file that a service stored for an owner. It holds what the file is, never where to read it: the
/// address is a signed URL created on demand.
/// </summary>
public sealed class StoredFile : AuditableEntity
{
    // Used by Entity Framework.
    private StoredFile()
    {
    }

    /// <summary>The identifier of the file.</summary>
    public Guid Id { get; private set; }

    /// <summary>The folder that holds the file. Its policy decides what is accepted and who may write.</summary>
    public string Folder { get; private set; } = string.Empty;

    /// <summary>The name of the blob inside the container of the folder.</summary>
    public string BlobName { get; private set; } = string.Empty;

    /// <summary>The name that the uploader gave the file, with no directory part.</summary>
    public string OriginalName { get; private set; } = string.Empty;

    /// <summary>The media type that the first bytes of the file show, not the one the uploader declared.</summary>
    public string ContentType { get; private set; } = string.Empty;

    /// <summary>The size of the file in bytes.</summary>
    public long Size { get; private set; }

    /// <summary>The SHA-256 hash of the content, in lower-case hexadecimal.</summary>
    public string Sha256 { get; private set; } = string.Empty;

    /// <summary>Where the file is in its life.</summary>
    public FileStatus Status { get; private set; }

    /// <summary>The owner of the file. It is opaque to this service: an account, a vehicle or anything else.</summary>
    public Guid OwnerId { get; private set; }

    /// <summary>The client id of the service that uploaded the file.</summary>
    public string UploadedBy { get; private set; } = string.Empty;

    /// <summary>When a pending file expires. It is <see langword="null"/> once the file is not pending.</summary>
    public DateTimeOffset? ExpiresAt { get; private set; }

    /// <summary>When the owner confirmed the file.</summary>
    public DateTimeOffset? ConfirmedAt { get; private set; }

    /// <summary>When the file was deleted.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>Records a new upload. The file is pending until its owner confirms it.</summary>
    /// <param name="folder">The folder that holds the file.</param>
    /// <param name="originalName">The name that the uploader gave the file.</param>
    /// <param name="contentType">The media type detected from the bytes.</param>
    /// <param name="extension">The file extension that goes with the detected type, without the dot.</param>
    /// <param name="size">The size in bytes.</param>
    /// <param name="sha256">The SHA-256 hash of the content, in lower-case hexadecimal.</param>
    /// <param name="ownerId">The owner of the file.</param>
    /// <param name="uploadedBy">The client id of the uploading service.</param>
    /// <param name="now">The current time.</param>
    /// <param name="pendingLifetime">How long the file may stay pending.</param>
    /// <returns>The new file.</returns>
    public static StoredFile Upload(
        string folder,
        string originalName,
        string contentType,
        string extension,
        long size,
        string sha256,
        Guid ownerId,
        string uploadedBy,
        DateTimeOffset now,
        TimeSpan pendingLifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentException.ThrowIfNullOrWhiteSpace(originalName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256);
        ArgumentException.ThrowIfNullOrWhiteSpace(uploadedBy);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

        if (pendingLifetime <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(pendingLifetime), pendingLifetime, "The lifetime must be positive.");

        if (ownerId == Guid.Empty)
            throw new ArgumentException("The owner is required.", nameof(ownerId));

        var id = Guid.CreateVersion7();

        return new StoredFile
        {
            Id = id,
            Folder = folder,
            BlobName = BlobNameOf(ownerId, id, extension),
            OriginalName = originalName,
            ContentType = contentType,
            Size = size,
            Sha256 = sha256,
            Status = FileStatus.Pending,
            OwnerId = ownerId,
            UploadedBy = uploadedBy,
            ExpiresAt = now + pendingLifetime,
        };
    }

    /// <summary>Tells whether the file is pending and its time to be confirmed is over.</summary>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true"/> when the file may be cleaned up.</returns>
    public bool IsExpired(DateTimeOffset now) => Status == FileStatus.Pending && ExpiresAt <= now;

    /// <summary>Keeps the file: the owner confirmed it. Confirming an active file again changes nothing.</summary>
    /// <param name="now">The current time.</param>
    /// <exception cref="BusinessException">The file was deleted or its time to be confirmed is over.</exception>
    public void Confirm(DateTimeOffset now)
    {
        if (Status == FileStatus.Active)
            return;

        if (Status == FileStatus.Deleted)
            throw new BusinessException("The file was deleted");

        if (IsExpired(now))
            throw new BusinessException("The upload expired before it was confirmed");

        Status = FileStatus.Active;
        ConfirmedAt = now;
        ExpiresAt = null;
    }

    /// <summary>Marks the file as deleted. The caller deletes the blob.</summary>
    /// <param name="now">The current time.</param>
    public void MarkDeleted(DateTimeOffset now)
    {
        if (Status == FileStatus.Deleted)
            return;

        Status = FileStatus.Deleted;
        DeletedAt = now;
        ExpiresAt = null;
    }

    private static string BlobNameOf(
        Guid ownerId,
        Guid id,
        string extension) => $"{ownerId:N}/{id:N}.{extension}";
}
