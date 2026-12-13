using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;
using Rotamo.Infrastructure.CrossCutting.Security.Models;
using Rotamo.Infrastructure.CrossCutting.Security.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Responses;

namespace Rotamo.Infrastructure.CrossCutting.Security.Services;

/// <summary>
/// Requests tokens with the client credentials flow and keeps each one, by scope, until it is close to expiry. Only one
/// request per scope is in flight at a time.
/// </summary>
/// <param name="httpClientFactory">Creates the client of the token endpoint.</param>
/// <param name="options">The client credentials settings.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class ClientCredentialsTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<ClientCredentialsOptions> options,
    TimeProvider timeProvider) : IClientCredentialsTokenProvider
{
    /// <summary>The name of the HTTP client that calls the token endpoint.</summary>
    public const string HttpClientName = "rotamo-token-endpoint";

    private readonly ConcurrentDictionary<string, CachedToken> _tokens = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public async ValueTask<string> GetAccessTokenAsync(
        string scope,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scope);

        if (TryGetValid(scope, out var cached))
            return cached;

        var gate = _locks.GetOrAdd(scope, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            // Another caller may have renewed the token while this one waited.
            if (TryGetValid(scope, out cached))
                return cached;

            var token = await RequestAsync(scope, cancellationToken);
            _tokens[scope] = token;
            return token.Value;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public void Invalidate(string scope) => _tokens.TryRemove(scope, out _);

    private bool TryGetValid(
        string scope,
        out string token)
    {
        var found = _tokens.TryGetValue(scope, out var cached);
        var stillValid = found && cached!.ExpiresAt - options.Value.RefreshSkew > timeProvider.GetUtcNow();

        token = stillValid ? cached!.Value : string.Empty;
        return stillValid;
    }

    private async Task<CachedToken> RequestAsync(
        string scope,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = settings.ClientId,
            ["client_secret"] = settings.ClientSecret,
            ["scope"] = scope,
        });

        var client = httpClientFactory.CreateClient(HttpClientName);
        using var response = await client.PostAsync(new Uri(settings.TokenEndpoint), content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        if (body is null || string.IsNullOrEmpty(body.AccessToken))
            throw new InvalidOperationException("The token endpoint returned no access token.");

        return new CachedToken(body.AccessToken, timeProvider.GetUtcNow().AddSeconds(body.ExpiresIn));
    }
}
