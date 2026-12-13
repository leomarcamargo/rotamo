using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.UnitTests.Fakes;

/// <summary>The queue of the files that wait to be deleted, in memory. An added entry joins the queue at once.</summary>
public sealed class FakeFileDeletionRepository : IFileDeletionRepository
{
    /// <summary>Gets the entries that are queued.</summary>
    public List<FileDeletion> Queued { get; } = [];

    public void Add(FileDeletion fileDeletion) => Queued.Add(fileDeletion);

    public Task<IReadOnlyList<FileDeletion>> ListPendingAsync(
        int take,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FileDeletion>>([.. Queued.OrderBy(fileDeletion => fileDeletion.RequestedAt).Take(take)]);

    public Task RemoveAsync(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        Queued.RemoveAll(fileDeletion => fileDeletion.FileId == fileId);
        return Task.CompletedTask;
    }
}
