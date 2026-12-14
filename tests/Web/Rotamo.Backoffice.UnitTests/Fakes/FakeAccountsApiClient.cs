using Rotamo.Backoffice.ApiClients.Abstractions;
using Rotamo.Backoffice.ApiClients.Models;

namespace Rotamo.Backoffice.UnitTests.Fakes;

/// <summary>An Accounts client that only lists: the counts by status and the newest accounts.</summary>
public sealed class FakeAccountsApiClient : IAccountsApiClient
{
    /// <summary>Gets how many accounts each status has. A status that is not here has none.</summary>
    public Dictionary<string, int> CountsByStatus { get; } = [];

    /// <summary>Gets the accounts that an unfiltered list returns.</summary>
    public List<AccountResponse> Recent { get; } = [];

    public Task<PagedResponse<AccountResponse>> ListAccountsAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var items = status is null ? Recent.Take(pageSize).ToList() : [];
        var total = status is null ? Recent.Count : CountsByStatus.GetValueOrDefault(status);

        return Task.FromResult(new PagedResponse<AccountResponse>(items, page, pageSize, total));
    }

    public Task<AccountResponse> GetAccountAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<IReadOnlyList<DocumentResponse>> ListDocumentsAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<PagedResponse<StatusChangeResponse>> ListStatusHistoryAsync(
        Guid id,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<AccountResponse> BlockAsync(
        Guid id,
        string reason,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<AccountResponse> UnblockAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
