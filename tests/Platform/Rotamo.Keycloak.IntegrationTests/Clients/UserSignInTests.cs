using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.Keycloak.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Keycloak.IntegrationTests.Clients;

// Signs in the way a browser does, against the real realm: the sign-in of the back office and the one of Scalar. Requires Docker.
[Collection(KeycloakDefinition.Name)]
public sealed class UserSignInTests(KeycloakFixture keycloakFixture)
{
    private const string BackofficeRedirect = "http://localhost:5100/signin-oidc";
    private const string ScalarRedirect = "http://localhost:5000/scalar/";

    [Fact]
    public async Task SignIn_WhenAnOperatorUsesTheBackoffice_ShouldReturnTheCodeAndATokenWithTheOperatorRole()
    {
        var pkce = PkcePair.Create();

        var code = await SignInAsync("rotamo-backoffice", BackofficeRedirect, pkce, "operator@demo", "Operator#Dev1");
        var token = await ExchangeAsync("rotamo-backoffice", KeycloakFixture.SecretOf("backoffice"), BackofficeRedirect, code, pkce.Verifier);

        token.AuthorizedParty.ShouldBe("rotamo-backoffice");
        token.Roles.ShouldContain("fleet-operator");
        token.Audiences.ShouldBeSubsetOf(["rotamo-accounts-api", "rotamo-fleet-api", "rotamo-rides-api", "rotamo-billing-api", "account"]);
        token.Audiences.ShouldContain("rotamo-fleet-api");
        token.Audiences.ShouldContain("rotamo-accounts-api");
    }

    [Fact]
    public async Task SignIn_WhenAnAccountUsesTheBackoffice_ShouldGetATokenWithoutTheOperatorRole()
    {
        var pkce = PkcePair.Create();

        var code = await SignInAsync("rotamo-backoffice", BackofficeRedirect, pkce, "account@demo", "Account#Dev1");
        var token = await ExchangeAsync("rotamo-backoffice", KeycloakFixture.SecretOf("backoffice"), BackofficeRedirect, code, pkce.Verifier);

        token.Roles.ShouldContain("account");
        token.Roles.ShouldNotContain("fleet-operator");
        token.Roles.ShouldNotContain("admin");
    }

    [Fact]
    public async Task SignIn_WhenOperatorUsesScalar_ShouldReturnATokenForEveryPublicApi()
    {
        var pkce = PkcePair.Create();

        var code = await SignInAsync("rotamo-scalar", ScalarRedirect, pkce, "operator@demo", "Operator#Dev1");
        var token = await ExchangeAsync("rotamo-scalar", clientSecret: null, ScalarRedirect, code, pkce.Verifier);

        token.AuthorizedParty.ShouldBe("rotamo-scalar");
        token.Roles.ShouldContain("fleet-operator");
        token.Audiences.ShouldContain("rotamo-accounts-api");
        token.Audiences.ShouldContain("rotamo-fleet-api");
        token.Audiences.ShouldContain("rotamo-rides-api");
    }

    [Fact]
    public async Task SignIn_WhenTheCodeIsExchangedWithAnotherVerifier_ShouldRefuseTheToken()
    {
        var pkce = PkcePair.Create();
        var code = await SignInAsync("rotamo-scalar", ScalarRedirect, pkce, "operator@demo", "Operator#Dev1");

        using var response = await keycloakFixture.ExchangeCodeAsync(
            "rotamo-scalar",
            clientSecret: null,
            ScalarRedirect,
            code,
            PkcePair.Create().Verifier);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("rotamo-scalar", "http://evil.test/")]
    [InlineData("rotamo-scalar", "http://localhost:5000/other")]
    [InlineData("rotamo-backoffice", "http://localhost:5100/elsewhere")]
    public async Task SignIn_WhenTheRedirectAddressIsOutsideTheClient_ShouldBeRefused(
        string clientId,
        string redirectUri)
    {
        using var response = await keycloakFixture.SignInAsync(clientId, redirectUri, PkcePair.Create(), "operator@demo", "Operator#Dev1");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SignIn_WhenThePasswordIsWrong_ShouldShowTheFormAgainWithoutACode()
    {
        using var response = await keycloakFixture.SignInAsync(
            "rotamo-scalar",
            ScalarRedirect,
            PkcePair.Create(),
            "operator@demo",
            "not-the-password");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Location.ShouldBeNull();
    }

    private async Task<string> SignInAsync(
        string clientId,
        string redirectUri,
        PkcePair pkce,
        string username,
        string password)
    {
        using var response = await keycloakFixture.SignInAsync(clientId, redirectUri, pkce, username, password);

        response.StatusCode.ShouldBe(HttpStatusCode.Found);
        var location = response.Headers.Location!;
        location.GetLeftPart(UriPartial.Path).ShouldBe(redirectUri);

        return System.Web.HttpUtility.ParseQueryString(location.Query)["code"]!;
    }

    private async Task<AccessToken> ExchangeAsync(
        string clientId,
        string? clientSecret,
        string redirectUri,
        string code,
        string codeVerifier)
    {
        using var response = await keycloakFixture.ExchangeCodeAsync(clientId, clientSecret, redirectUri, code, codeVerifier);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return AccessToken.Parse(body.GetProperty("access_token").GetString()!);
    }
}
