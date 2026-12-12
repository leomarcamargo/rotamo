using Rotamo.Infrastructure.CrossCutting.Security.Abstractions;

namespace Rotamo.BuildingBlocks.Tests.Fakes;

/// <summary>Hands out a token named after the scope and records the scopes asked for.</summary>
public sealed class RecordingTokenProvider : IClientCredentialsTokenProvider
{
    public List<string> Scopes { get; } = [];

    public ValueTask<string> GetAccessTokenAsync(
        string scope,
        CancellationToken cancellationToken)
    {
        Scopes.Add(scope);
        return ValueTask.FromResult($"token-for-{scope}");
    }
}
