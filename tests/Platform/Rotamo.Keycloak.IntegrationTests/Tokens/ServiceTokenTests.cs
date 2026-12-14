using System.Net;
using Rotamo.Keycloak.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Keycloak.IntegrationTests.Tokens;

// Checks what each service client receives from the imported realm. Requires Docker.
// A service asks for the audience of the API it calls (a scope named after it) and for the permission scopes of that
// call, so a token carries nothing more than the call needs.
[Collection(KeycloakDefinition.Name)]
public sealed class ServiceTokenTests(KeycloakFixture keycloakFixture)
{
    private const string AllPermissionScopes =
        "fleet.reservations.write fleet.telemetry.read accounts.payment-methods.read accounts.contacts.read accounts.status.read fleet.telemetry.ingest payments.webhooks.write";

    public static TheoryData<string, string, string, string> GrantedTokens => new()
    {
        { "fleet", "rotamo-files-api files.write files.read files.delete", "files.write files.read files.delete", "rotamo-files-api" },
        { "rides", "rotamo-fleet-api fleet.reservations.write fleet.telemetry.read", "fleet.reservations.write fleet.telemetry.read", "rotamo-fleet-api" },
        { "rides", "rotamo-fleet-api fleet.telemetry.read", "fleet.telemetry.read", "rotamo-fleet-api" },
        { "rides", "rotamo-accounts-api accounts.status.read", "accounts.status.read", "rotamo-accounts-api" },
        { "payments", "rotamo-accounts-api accounts.payment-methods.read", "accounts.payment-methods.read", "rotamo-accounts-api" },
        { "notifications", "rotamo-accounts-api accounts.contacts.read", "accounts.contacts.read", "rotamo-accounts-api" },
        { "simulator", "rotamo-fleet-api fleet.telemetry.ingest", "fleet.telemetry.ingest", "rotamo-fleet-api" },
        { "simulator", "rotamo-payments-api payments.webhooks.write", "payments.webhooks.write", "rotamo-payments-api" },
        { "simulator", "rotamo-fleet-api rotamo-payments-api fleet.telemetry.ingest payments.webhooks.write", "fleet.telemetry.ingest payments.webhooks.write", "rotamo-fleet-api rotamo-payments-api" }
    };

    [Theory]
    [MemberData(nameof(GrantedTokens))]
    public async Task GetToken_ShouldContainOnlyTheRequestedScopesAndAudience(
        string client,
        string requested,
        string expectedScopes,
        string expectedAudiences)
    {
        var token = await keycloakFixture.GetTokenAsync(client, requested);

        token.AuthorizedParty.ShouldBe($"rotamo-{client}");
        token.Scopes.ShouldBe(expectedScopes.Split(' '), ignoreOrder: true);
        token.Audiences.ShouldBe(expectedAudiences.Split(' '), ignoreOrder: true);
    }

    [Theory]
    [InlineData("rides")]
    [InlineData("payments")]
    [InlineData("simulator")]
    [InlineData("accounts")]
    [InlineData("fleet")]
    [InlineData("billing")]
    public async Task GetToken_WhenNothingIsRequested_ShouldContainNoScopeAndNoAudience(string client)
    {
        var token = await keycloakFixture.GetTokenAsync(client, scopes: null);

        token.Scopes.ShouldBeEmpty();
        token.Audiences.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("rides", "payments.webhooks.write")]
    [InlineData("rides", "accounts.contacts.read")]
    [InlineData("rides", "rotamo-payments-api")]
    [InlineData("payments", "fleet.reservations.write")]
    [InlineData("payments", "rotamo-fleet-api")]
    [InlineData("simulator", "fleet.reservations.write")]
    [InlineData("simulator", "rotamo-accounts-api")]
    [InlineData("fleet", "fleet.reservations.write")]
    [InlineData("fleet", "rotamo-accounts-api")]
    [InlineData("billing", "rotamo-payments-api")]
    public async Task GetToken_WhenAScopeOrAudienceIsNotGranted_ShouldBeRefused(
        string client,
        string scope)
    {
        using var response = await keycloakFixture.RequestTokenAsync(client, scope);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("invalid_scope");
    }

    [Fact]
    public async Task GetToken_WhenAskingForEveryPermissionScope_ShouldRefuseAClientThatLacksSome()
    {
        using var response = await keycloakFixture.RequestTokenAsync("rides", AllPermissionScopes);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetToken_WhenTheSecretIsWrong_ShouldBeRefused()
    {
        using var response = await keycloakFixture.RequestTokenAsync(
            "rides",
            scopes: null,
            secret: KeycloakFixture.SecretOf("payments"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetToken_WhenTheClientIsTheBackoffice_ShouldBeRefused()
    {
        // The back office signs users in with the authorization code flow and has no service account.
        using var response = await keycloakFixture.RequestTokenAsync("backoffice", scopes: null);

        response.IsSuccessStatusCode.ShouldBeFalse();
    }
}
