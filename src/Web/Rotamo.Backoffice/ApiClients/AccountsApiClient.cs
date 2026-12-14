using Rotamo.Backoffice.ApiClients.Abstractions;
using Rotamo.Backoffice.ApiClients.Models;
using Rotamo.Backoffice.Authentication.Abstractions;

namespace Rotamo.Backoffice.ApiClients;

/// <summary>The <see cref="IAccountsApiClient"/> over HTTP.</summary>
/// <param name="httpClient">The client pointed at the Accounts API.</param>
/// <param name="currentUserSession">The session of the circuit that uses the client.</param>
public sealed class AccountsApiClient(
    HttpClient httpClient,
    ICurrentUserSession currentUserSession) : BackofficeApiClient(httpClient, currentUserSession), IAccountsApiClient
{
    private const string AccountsUri = "api/v1/accounts";

    /// <inheritdoc />
    public Task<PagedResponse<AccountResponse>> ListAccountsAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = $"?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrEmpty(status))
            query += $"&status={Uri.EscapeDataString(status)}";

        return SendAsync<PagedResponse<AccountResponse>>(HttpMethod.Get, AccountsUri + query, cancellationToken);
    }

    /// <inheritdoc />
    public Task<AccountResponse> GetAccountAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        SendAsync<AccountResponse>(HttpMethod.Get, $"{AccountsUri}/{id}", cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<DocumentResponse>> ListDocumentsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        await SendAsync<List<DocumentResponse>>(HttpMethod.Get, $"{AccountsUri}/{id}/documents", cancellationToken);

    /// <inheritdoc />
    public Task<PagedResponse<StatusChangeResponse>> ListStatusHistoryAsync(
        Guid id,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        SendAsync<PagedResponse<StatusChangeResponse>>(
            HttpMethod.Get,
            $"{AccountsUri}/{id}/status-history?page={page}&pageSize={pageSize}",
            cancellationToken);

    /// <inheritdoc />
    public Task<AccountResponse> BlockAsync(
        Guid id,
        string reason,
        CancellationToken cancellationToken) =>
        SendJsonAsync<AccountResponse>(
            HttpMethod.Post,
            $"{AccountsUri}/{id}/block",
            new BlockAccountRequest(reason),
            cancellationToken);

    /// <inheritdoc />
    public Task<AccountResponse> UnblockAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        SendAsync<AccountResponse>(HttpMethod.Post, $"{AccountsUri}/{id}/unblock", cancellationToken);
}
