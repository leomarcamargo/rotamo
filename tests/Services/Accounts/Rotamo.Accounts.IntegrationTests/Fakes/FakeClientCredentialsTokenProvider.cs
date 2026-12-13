using System.Collections.Concurrent;
using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;

namespace Rotamo.Accounts.IntegrationTests.Fakes;

/// <summary>Stands in for Keycloak: hands out a fixed token and records the scopes that were asked for.</summary>
public sealed class FakeClientCredentialsTokenProvider : IClientCredentialsTokenProvider
{
    /// <summary>The token every call receives.</summary>
    public const string Token = "fake-service-token";

    /// <summary>Gets the scopes requested so far, one entry per call.</summary>
    public ConcurrentBag<string> RequestedScopes { get; } = [];

    public void Invalidate(string scope)
    {
    }

    public ValueTask<string> GetAccessTokenAsync(
        string scope,
        CancellationToken cancellationToken)
    {
        RequestedScopes.Add(scope);
        return ValueTask.FromResult(Token);
    }
}
