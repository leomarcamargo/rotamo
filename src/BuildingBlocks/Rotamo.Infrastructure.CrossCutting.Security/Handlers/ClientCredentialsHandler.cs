using System.Net;
using System.Net.Http.Headers;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;

namespace Rotamo.Infrastructure.CrossCutting.Security.Handlers;

/// <summary>
/// Adds the access token of the service to each outgoing request. The scope comes from the request itself (see
/// <c>WithTokenScope</c>), so each call asks only for what it needs.
/// </summary>
/// <param name="clientCredentialsTokenProvider">Gets the token for a scope.</param>
public sealed class ClientCredentialsHandler(IClientCredentialsTokenProvider clientCredentialsTokenProvider) : DelegatingHandler
{
    /// <summary>The request option that carries the scope of the call.</summary>
    public static readonly HttpRequestOptionsKey<string> ScopeKey = new("rotamo.token-scope");

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!request.Options.TryGetValue(ScopeKey, out var scope))
            throw new InvalidOperationException("The request has no token scope. Call WithTokenScope before sending it.");

        var token = await clientCredentialsTokenProvider.GetAccessTokenAsync(scope, cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await base.SendAsync(request, cancellationToken);

        // The API did not accept the token (for example the identity provider changed its keys): the next call gets a
        // new one instead of repeating the refused one until it expires. This call is not repeated, because a request
        // cannot be sent twice.
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            clientCredentialsTokenProvider.Invalidate(scope);

        return response;
    }
}
