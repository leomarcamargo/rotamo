using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;

namespace Rotamo.Rides.IntegrationTests.Fakes;

/// <summary>Stands in for the Accounts service at the HTTP level, so the real client of Rides is exercised.</summary>
public sealed class FakeAccountsHandler : HttpMessageHandler
{
    private readonly ConcurrentDictionary<Guid, string> _statuses = new();
    private int _requests;

    /// <summary>Gets or sets a value indicating whether Accounts answers with a server error, as in an outage.</summary>
    public bool Unavailable { get; set; }

    /// <summary>Gets how many status requests Accounts received.</summary>
    public int Requests => Volatile.Read(ref _requests);

    /// <summary>Gets the <c>Authorization</c> header of the last request, or <see langword="null"/> when it had none.</summary>
    public string? LastAuthorization { get; private set; }

    /// <summary>Gets the path of the last request.</summary>
    public string? LastPath { get; private set; }

    /// <summary>Makes Accounts know an account with a status. An account never added is unknown.</summary>
    /// <param name="accountId">The account identifier.</param>
    /// <param name="status">The status by name, such as <c>Active</c> or <c>Blocked</c>.</param>
    public void SetStatus(
        Guid accountId,
        string status) => _statuses[accountId] = status;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _requests);
        LastAuthorization = request.Headers.Authorization?.ToString();
        LastPath = request.RequestUri!.AbsolutePath;

        if (Unavailable)
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        // The only route Rides calls: /api/v1/accounts/{id}/status.
        var segments = request.RequestUri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var accountId = Guid.Parse(segments[3]);

        // Like the real service: an account it does not know is a 200 with "exists": false.
        var exists = _statuses.TryGetValue(accountId, out var status);

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { accountId, exists, status }),
        });
    }
}
