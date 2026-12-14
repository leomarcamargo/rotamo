using System.Net.Http.Headers;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;

namespace Rotamo.Rides.IntegrationTests.Extensions;

/// <summary>Signs test requests in.</summary>
internal static class HttpRequestMessageExtensions
{
    /// <summary>Sends the request as an account, with a token whose <c>sub</c> is the account id.</summary>
    /// <param name="request">The request.</param>
    /// <param name="accountId">The account.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithAccount(
        this HttpRequestMessage request,
        Guid accountId) =>
        request.WithToken(TestTokenIssuer.ForUser(accountId, Audiences.RidesApi, Roles.Account));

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
