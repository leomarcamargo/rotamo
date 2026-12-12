using System.Net.Http.Headers;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;

namespace Rotamo.Rides.IntegrationTests.Extensions;

/// <summary>Signs test requests in.</summary>
internal static class HttpRequestMessageExtensions
{
    /// <summary>Sends the request as a rider, with a token whose <c>sub</c> is the rider id.</summary>
    /// <param name="request">The request.</param>
    /// <param name="riderId">The rider.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithRider(
        this HttpRequestMessage request,
        Guid riderId) =>
        request.WithToken(TestTokenIssuer.ForUser(riderId, Audiences.RidesApi, Roles.Rider));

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
