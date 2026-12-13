using Rotamo.Accounts.Domain.Abstractions;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.UnitTests.Fakes;

/// <summary>
/// A document repository in memory. Superseding the current document is a single statement of the real repository, so it
/// is covered by the integration tests; here an added document only joins the list.
/// </summary>
public sealed class FakeDocumentRepository : IDocumentRepository
{
    /// <summary>Gets the documents that are stored.</summary>
    public List<Document> Stored { get; } = [];

    /// <summary>Gets or sets what <see cref="AddAsync"/> throws, as a conflicting request does.</summary>
    public Exception? AddFailure { get; set; }

    public Task<IReadOnlyList<Document>> ListByAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Document>>(
            [.. Stored.Where(document => document.AccountId == accountId).OrderByDescending(document => document.SubmittedAt)]);

    public Task AddAsync(
        Document document,
        CancellationToken cancellationToken)
    {
        if (AddFailure is not null)
            return Task.FromException(AddFailure);

        Stored.Add(document);
        return Task.CompletedTask;
    }
}
