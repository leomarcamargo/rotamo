using Rotamo.Domain.Core.Entities;

namespace Rotamo.Accounts.Domain.Entities;

/// <summary>
/// A file in the Files service that no account points at any more and that still has to be deleted there. It is saved in
/// the same transaction that stops pointing at the file, so a failed delete is never forgotten: a job retries it until
/// Files has deleted it.
/// </summary>
public sealed class FileDeletion : AuditableEntity
{
    // Used by Entity Framework.
    private FileDeletion()
    {
    }

    /// <summary>The file to delete, which is also the identifier: a file is queued once.</summary>
    public Guid FileId { get; private set; }

    /// <summary>When the file was queued.</summary>
    public DateTimeOffset RequestedAt { get; private set; }

    /// <summary>Queues a file for deletion.</summary>
    /// <param name="fileId">The file in the Files service.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The new entry.</returns>
    public static FileDeletion Request(
        Guid fileId,
        TimeProvider timeProvider)
    {
        if (fileId == Guid.Empty)
            throw new ArgumentException("A deletion needs a file.", nameof(fileId));

        ArgumentNullException.ThrowIfNull(timeProvider);

        return new FileDeletion
        {
            FileId = fileId,
            RequestedAt = timeProvider.GetUtcNow(),
        };
    }
}
