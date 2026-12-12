using Shouldly;

namespace Rotamo.AppHost.Tests.Realms;

public sealed class RealmFileTests
{
    [Fact]
    public void ReadRealm_ShouldHoldNoSecretOnlyPlaceholders()
    {
        var secrets = RepositoryFiles.ReadRealm()
            .GetProperty("clients")
            .EnumerateArray()
            .Where(client => client.TryGetProperty("secret", out _))
            .Select(client => client.GetProperty("secret").GetString()!)
            .ToList();

        secrets.ShouldNotBeEmpty();
        secrets.ShouldAllBe(secret => secret.StartsWith("${KEYCLOAK_CLIENT_", StringComparison.Ordinal) && secret.EndsWith("_SECRET}", StringComparison.Ordinal));
    }

    [Fact]
    public void ReadRealm_ShouldNotIncludeTheOldSharedTestClient()
    {
        var clientIds = RepositoryFiles.ReadRealm()
            .GetProperty("clients")
            .EnumerateArray()
            .Select(client => client.GetProperty("clientId").GetString())
            .ToList();

        clientIds.ShouldNotContain("rotamo-test");
    }
}
