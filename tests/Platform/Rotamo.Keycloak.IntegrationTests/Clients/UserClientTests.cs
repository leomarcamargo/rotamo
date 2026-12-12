using System.Text.Json;
using Rotamo.Keycloak.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Keycloak.IntegrationTests.Clients;

// Checks the clients that users sign in with. Requires Docker.
[Collection(KeycloakDefinition.Name)]
public sealed class UserClientTests(KeycloakFixture keycloakFixture)
{
    [Fact]
    public async Task GetClient_WhenTheClientIsTheBackoffice_ShouldBeAConfidentialClientWithCodeAndPkce()
    {
        var client = await keycloakFixture.GetClientAsync("rotamo-backoffice");

        client.GetProperty("publicClient").GetBoolean().ShouldBeFalse();
        client.GetProperty("standardFlowEnabled").GetBoolean().ShouldBeTrue();
        client.GetProperty("directAccessGrantsEnabled").GetBoolean().ShouldBeFalse();
        client.GetProperty("serviceAccountsEnabled").GetBoolean().ShouldBeFalse();
        client.GetProperty("attributes").GetProperty("pkce.code.challenge.method").GetString().ShouldBe("S256");
        RedirectUris(client).ShouldBe(["http://localhost:5100/signin-oidc"]);
    }

    [Fact]
    public async Task GetClient_WhenTheClientIsScalar_ShouldBeAPublicClientWithCodeAndPkce()
    {
        var client = await keycloakFixture.GetClientAsync("rotamo-scalar");

        client.GetProperty("publicClient").GetBoolean().ShouldBeTrue();
        client.GetProperty("standardFlowEnabled").GetBoolean().ShouldBeTrue();
        client.GetProperty("directAccessGrantsEnabled").GetBoolean().ShouldBeFalse();
        client.GetProperty("attributes").GetProperty("pkce.code.challenge.method").GetString().ShouldBe("S256");
        RedirectUris(client).ShouldBe(["http://localhost:5000/scalar/*"]);
    }

    private static string[] RedirectUris(JsonElement client) => client
        .GetProperty("redirectUris")
        .EnumerateArray()
        .Select(uri => uri.GetString()!)
        .ToArray();
}
