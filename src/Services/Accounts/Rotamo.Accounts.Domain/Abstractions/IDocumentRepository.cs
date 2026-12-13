using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Domain.Abstractions;

/// <summary>Stores the documents of the accounts.</summary>
public interface IDocumentRepository
{
    /// <summary>Lists the documents of an account with their parameters, the most recently submitted first, including the superseded ones.</summary>
    /// <param name="accountId">The account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The documents, none when the account has none.</returns>
    Task<IReadOnlyList<Document>> ListByAccountAsync(
        Guid accountId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Adds a document. It replaces the current document of the same type, which is kept and marked as superseded, in
    /// one transaction, so the account has one current document of each type at any time.
    /// </summary>
    /// <param name="document">The new document.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>A task that completes when it is saved.</returns>
    /// <exception cref="BusinessException">The documents of the account were changed by another request.</exception>
    Task AddAsync(
        Document document,
        CancellationToken cancellationToken);
}
