using Rotamo.Backoffice.ApiClients.Exceptions;
using Rotamo.Backoffice.ApiClients.Models;

namespace Rotamo.Backoffice.ApiClients.Abstractions;

/// <summary>The calls the back office makes to the Accounts API, with the token of the signed-in operator.</summary>
public interface IAccountsApiClient
{
    /// <summary>Lists one page of accounts, the most recent first.</summary>
    /// <param name="status">Only this status, when given.</param>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="pageSize">How many accounts a page holds.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<PagedResponse<AccountResponse>> ListAccountsAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Reads an account.</summary>
    /// <param name="id">The account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The account.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<AccountResponse> GetAccountAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Lists the documents of an account.</summary>
    /// <param name="id">The account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The documents, the current ones and the replaced ones.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<IReadOnlyList<DocumentResponse>> ListDocumentsAsync(
        Guid id,
        CancellationToken cancellationToken);

    /// <summary>Lists one page of the status history of an account, the most recent first.</summary>
    /// <param name="id">The account.</param>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="pageSize">How many entries a page holds.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The page.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<PagedResponse<StatusChangeResponse>> ListStatusHistoryAsync(
        Guid id,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Blocks an account.</summary>
    /// <param name="id">The account.</param>
    /// <param name="reason">Why it is blocked.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The account.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<AccountResponse> BlockAsync(
        Guid id,
        string reason,
        CancellationToken cancellationToken);

    /// <summary>Unblocks an account.</summary>
    /// <param name="id">The account.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The account.</returns>
    /// <exception cref="ApiException">The API refused the request.</exception>
    Task<AccountResponse> UnblockAsync(
        Guid id,
        CancellationToken cancellationToken);
}
