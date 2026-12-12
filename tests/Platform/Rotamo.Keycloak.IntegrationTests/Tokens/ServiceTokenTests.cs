using System.Net;
using Rotamo.Keycloak.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Keycloak.IntegrationTests.Tokens;

// Checks what each service client receives from the imported realm. Requires Docker.
[Collection(KeycloakDefinition.Name)]
public sealed class ServiceTokenTests(KeycloakFixture keycloakFixture)
{
    private const string AllPermissionScopes =
        "fleet.reservations.write fleet.telemetry.read accounts.payment-methods.read accounts.contacts.read fleet.telemetry.ingest payments.webhooks.write";

    public static TheoryData<string, string, string> GrantedTokens => new()
    {
        { "rides", "fleet.reservations.write fleet.telemetry.read", "rotamo-fleet-api" },
        { "payments", "accounts.payment-methods.read", "rotamo-accounts-api" },
        { "notifications", "accounts.contacts.read", "rotamo-accounts-api" },
        { "simulator", "fleet.telemetry.ingest payments.webhooks.write", "rotamo-fleet-api rotamo-payments-api" },
        { "accounts", "", "" },
        { "fleet", "", "" },
        { "billing", "", "" }
    };

    [Theory]
    [MemberData(nameof(GrantedTokens))]
    public async Task GetToken_ShouldContainOnlyTheGrantedScopesAndTheTargetAudience(
        string client,
        string expectedScopes,
        string expectedAudiences)
    {
        var requested = expectedScopes.Length == 0 ? null : expectedScopes;

        var token = await keycloakFixture.GetTokenAsync(client, requested);

        token.AuthorizedParty.ShouldBe($"rotamo-{client}");
        token.Scopes.ShouldBe(expectedScopes.Split(' ', StringSplitOptions.RemoveEmptyEntries), ignoreOrder: true);
        token.Audiences.ShouldBe(expectedAudiences.Split(' ', StringSplitOptions.RemoveEmptyEntries), ignoreOrder: true);
    }

    [Fact]
    public async Task GetToken_WhenNoScopeIsRequested_ShouldContainNoPermissionScope()
    {
        var token = await keycloakFixture.GetTokenAsync("rides", scopes: null);

        token.Scopes.ShouldBeEmpty();
        token.Audiences.ShouldBe(["rotamo-fleet-api"]);
    }

    [Theory]
    [InlineData("rides", "payments.webhooks.write")]
    [InlineData("rides", "accounts.contacts.read")]
    [InlineData("payments", "fleet.reservations.write")]
    [InlineData("simulator", "fleet.reservations.write")]
    [InlineData("fleet", "fleet.reservations.write")]
    public async Task GetToken_WhenAScopeIsNotGranted_ShouldBeRefused(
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
