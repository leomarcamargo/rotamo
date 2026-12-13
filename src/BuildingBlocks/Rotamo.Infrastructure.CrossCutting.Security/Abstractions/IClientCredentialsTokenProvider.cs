namespace Rotamo.Infrastructure.CrossCutting.Security.Abstractions;

/// <summary>Gets the access token a service uses to call another service.</summary>
public interface IClientCredentialsTokenProvider
{
    /// <summary>Gets a token for the scope, from the cache while it is valid.</summary>
    /// <param name="scope">The space separated scope of the call: the audience of the API and its permission scopes.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The access token.</returns>
    ValueTask<string> GetAccessTokenAsync(
        string scope,
        CancellationToken cancellationToken);

    /// <summary>
    /// Drops the cached token of a scope, for example after the API refused it, so the next call asks for a new one.
    /// </summary>
    /// <param name="scope">The scope of the token to drop.</param>
    void Invalidate(string scope);
}
