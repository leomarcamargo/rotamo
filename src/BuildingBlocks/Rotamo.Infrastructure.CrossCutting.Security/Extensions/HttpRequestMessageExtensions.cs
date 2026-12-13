using Rotamo.Infrastructure.CrossCutting.Security.Handlers;

namespace Rotamo.Infrastructure.CrossCutting.Security.Extensions;

/// <summary>Sets what a service-to-service call asks the identity provider for.</summary>
public static class HttpRequestMessageExtensions
{
    /// <summary>Sets the audience and the permission scopes of the token this request is sent with.</summary>
    /// <param name="request">The request.</param>
    /// <param name="audience">The audience scope of the API being called.</param>
    /// <param name="scopes">The permission scopes the call needs.</param>
    /// <returns>The same request, for chaining.</returns>
    public static HttpRequestMessage WithTokenScope(
        this HttpRequestMessage request,
        string audience,
        params string[] scopes)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(audience);

        request.Options.Set(ClientCredentialsHandler.ScopeKey, string.Join(' ', [audience, .. scopes]));
        return request;
    }
}
