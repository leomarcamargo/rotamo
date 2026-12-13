using System.Net.Http.Headers;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;

namespace Rotamo.Files.IntegrationTests.Extensions;

/// <summary>Signs test requests in.</summary>
internal static class HttpRequestMessageExtensions
{
    /// <summary>Sends the request as a service, with the token of its client and its scopes, for the audience of Files.</summary>
    /// <param name="request">The request.</param>
    /// <param name="clientId">The client id of the service.</param>
    /// <param name="scopes">The permission scopes of the token.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithService(
        this HttpRequestMessage request,
        string clientId,
        params string[] scopes) =>
        request.WithToken(TestTokenIssuer.ForService(clientId, Audiences.FilesApi, scopes));

    /// <summary>Sends the request as the Accounts service with all three Files scopes.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage AsAccounts(this HttpRequestMessage request) =>
        request.WithService(ClientIds.Accounts, Scopes.FilesWrite, Scopes.FilesRead, Scopes.FilesDelete);

    /// <summary>Sends the request with a bearer token.</summary>
    /// <param name="request">The request.</param>
    /// <param name="token">The access token.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithToken(
        this HttpRequestMessage request,
        string token)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}
