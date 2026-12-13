using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Rotamo.Rides.Application.Clients.Accounts.Models;

namespace Rotamo.Rides.Application.Clients.Accounts;

/// <summary>
/// The HTTP implementation of <see cref="IAccountsClient"/>. Handlers depend on the interface, never on this class.
/// </summary>
/// <param name="httpClient">The client pointed at the Accounts service.</param>
public sealed class AccountsClient(HttpClient httpClient) : IAccountsClient
{
    private const string BlockedStatus = "Blocked";

    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public async Task<bool> IsBlockedAsync(
        Guid accountId,
        CancellationToken cancellationToken)
    {
        var uri = new Uri($"/api/v1/accounts/{accountId}/status", UriKind.Relative);
        using var request = new HttpRequestMessage(HttpMethod.Get, uri)
            .WithTokenScope(Audiences.AccountsApi, Scopes.AccountsStatusRead);

        using var response = await SendAsync(request, cancellationToken);

        // Accounts answers 200 for an account it does not know (Exists is false), so a 404 means that the route is not
        // there, for instance a wrong address, and the status is not known.
        EnsureSuccess(response);
        var body = await response.Content
            .ReadFromJsonAsync<AccountStatusResponse>(_jsonSerializerOptions, cancellationToken);

        return body?.Status == BlockedStatus;
    }

    // The answer decides whether a ride may start, so a service that cannot be reached refuses the start instead of
    // letting a blocked account through.
    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.SendAsync(request, cancellationToken);
        }
        catch (Exception exception) when (
            exception is HttpRequestException ||
            (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new DependencyUnavailableException("The status of the account could not be checked. Try again shortly", exception);
        }
    }

    // A refused token is a configuration problem, not a failure of Accounts: the message names it so the log is not
    // just "403 (Forbidden)".
    private static void EnsureSuccess(HttpResponseMessage response)
    {
        var refused = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
        if (refused)
        {
            throw new HttpRequestException(
                $"Accounts refused the token of Rides ({(int)response.StatusCode}). Check the audience, the scopes and the client of 'rotamo-rides' in Keycloak.",
                inner: null,
                response.StatusCode);
        }

        if (!response.IsSuccessStatusCode)
            throw new DependencyUnavailableException($"Accounts answered {(int)response.StatusCode} when the status of the account was asked");
    }
}
