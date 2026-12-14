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
    public async Task GetClient_WhenTheClientIsTheBackoffice_ShouldAllowOnlyItsOwnAddressAfterSignOut()
    {
        var client = await keycloakFixture.GetClientAsync("rotamo-backoffice");

        client.GetProperty("attributes").GetProperty("post.logout.redirect.uris").GetString().ShouldBe("http://localhost:5100/*");
    }

    [Fact]
    public async Task GetLoginPage_ShouldUseTheRotamoTheme()
    {
        const string Query = "client_id=rotamo-backoffice&redirect_uri=http%3A%2F%2Flocalhost%3A5100%2Fsignin-oidc&response_type=code&scope=openid&code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM&code_challenge_method=S256";

        var page = await keycloakFixture.HttpClient.GetStringAsync(
            $"/realms/rotamo/protocol/openid-connect/auth?{Query}",
            TestContext.Current.CancellationToken);

        page.ShouldContain("/login/rotamo/css/rotamo.css");
        page.ShouldContain("Sign in to Rotamo");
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
