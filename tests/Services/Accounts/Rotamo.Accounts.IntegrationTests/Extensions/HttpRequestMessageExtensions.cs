using System.Net.Http.Headers;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;

namespace Rotamo.Accounts.IntegrationTests.Extensions;

/// <summary>Signs test requests in.</summary>
internal static class HttpRequestMessageExtensions
{
    /// <summary>The e-mail that <see cref="WithAccount"/> puts in the token. Each account has its own.</summary>
    /// <param name="accountId">The account.</param>
    /// <returns>The e-mail address.</returns>
    public static string EmailOf(Guid accountId) => $"{accountId:N}@demo.rotamo.local";

    /// <summary>Sends the request as an account with the <c>account</c> role, with a token whose <c>sub</c> is the account id.</summary>
    /// <param name="request">The request.</param>
    /// <param name="accountId">The account.</param>
    /// <param name="name">The display name in the token.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithAccount(
        this HttpRequestMessage request,
        Guid accountId,
        string name = "Ana Souza") =>
        request.WithToken(TestTokenIssuer.ForProfile(accountId, Audiences.AccountsApi, name, EmailOf(accountId), Roles.Account));

    /// <summary>Sends the request as an operator of the back office.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithOperator(this HttpRequestMessage request) =>
        request.WithOperator(Guid.CreateVersion7());

    /// <summary>Sends the request as a given operator of the back office, whose id is the <c>sub</c> of the token.</summary>
    /// <param name="request">The request.</param>
    /// <param name="operatorId">The operator.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithOperator(
        this HttpRequestMessage request,
        Guid operatorId) =>
        request.WithToken(TestTokenIssuer.ForUser(operatorId, Audiences.AccountsApi, Roles.FleetOperator));

    /// <summary>Sends the request as a service, with the token of its client and its scopes.</summary>
    /// <param name="request">The request.</param>
    /// <param name="clientId">The client id of the service.</param>
    /// <param name="scopes">The permission scopes of the token.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithService(
        this HttpRequestMessage request,
        string clientId,
        params string[] scopes) =>
        request.WithToken(TestTokenIssuer.ForService(clientId, Audiences.AccountsApi, scopes));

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
