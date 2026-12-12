using System.Text.Json;
using Rotamo.Keycloak.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Keycloak.IntegrationTests.Realms;

/// <summary>Checks the versioned realm file itself. Needs no Docker.</summary>
public sealed class RealmFileTests
{
    [Fact]
    public void ReadRealm_ShouldHoldNoSecretOnlyPlaceholders()
    {
        var realm = ReadRealm();

        var secrets = realm
            .GetProperty("clients")
            .EnumerateArray()
            .Where(client => client.TryGetProperty("secret", out _))
            .Select(client => client.GetProperty("secret").GetString()!)
            .ToList();

        secrets.Count.ShouldBe(KeycloakFixture.Clients.Count);
        secrets.ShouldAllBe(secret => secret.StartsWith("${KEYCLOAK_CLIENT_", StringComparison.Ordinal) && secret.EndsWith("_SECRET}", StringComparison.Ordinal));
    }

    [Fact]
    public void ReadRealm_ShouldNotIncludeTheOldSharedTestClient()
    {
        var clientIds = ReadRealm()
            .GetProperty("clients")
            .EnumerateArray()
            .Select(client => client.GetProperty("clientId").GetString())
            .ToList();

        clientIds.ShouldNotContain("rotamo-test");
        clientIds.Count(clientId => clientId!.StartsWith("rotamo-", StringComparison.Ordinal)).ShouldBe(KeycloakFixture.Clients.Count + 1);
    }

    private static JsonElement ReadRealm()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Rotamo.slnx")))
            directory = directory.Parent;

        var path = Path.Combine(directory!.FullName, "infra", "keycloak", "realm-rotamo.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        return document.RootElement.Clone();
    }
}
