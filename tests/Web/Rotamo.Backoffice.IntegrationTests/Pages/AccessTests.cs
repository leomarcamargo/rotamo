using System.Net;
using Rotamo.Backoffice.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Backoffice.IntegrationTests.Pages;

public sealed class AccessTests(BackofficeApplicationFactory backofficeApplicationFactory) : IClassFixture<BackofficeApplicationFactory>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/")]
    [InlineData("/vehicles")]
    [InlineData("/vehicles/new")]
    [InlineData("/accounts")]
    public async Task Page_WhenThereIsNoSession_ShouldSendTheBrowserToKeycloak(string path)
    {
        using var browser = backofficeApplicationFactory.CreateBrowser();

        var response = await browser.GetAsync(path, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        var location = response.Headers.Location!.ToString();
        location.ShouldStartWith(BackofficeApplicationFactory.AuthorizationEndpoint);
        location.ShouldContain("client_id=rotamo-backoffice");
        location.ShouldContain("response_type=code");
        location.ShouldContain("code_challenge=");
        location.ShouldContain("code_challenge_method=S256");
        location.ShouldContain("scope=openid");
    }

    [Fact]
    public async Task Login_ShouldSendTheBrowserToKeycloakWithoutASession()
    {
        using var browser = backofficeApplicationFactory.CreateBrowser();

        var response = await browser.GetAsync("/login?returnUrl=%2Fvehicles", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldStartWith(BackofficeApplicationFactory.AuthorizationEndpoint);
    }

    [Theory]
    [InlineData("account")]
    [InlineData("offline_access")]
    [InlineData("rider")]
    public async Task Page_WhenTheUserIsNotAnOperator_ShouldGoToAccessDenied(string roles)
    {
        using var browser = backofficeApplicationFactory.CreateBrowser(roles);

        var response = await browser.GetAsync("/vehicles", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().ShouldContain("/access-denied");
    }

    [Theory]
    [InlineData("fleet-operator", "/")]
    [InlineData("admin", "/")]
    [InlineData("fleet-operator", "/vehicles")]
    [InlineData("admin", "/accounts")]
    public async Task Page_WhenTheUserIsAnOperatorOrAdmin_ShouldRender(
        string roles,
        string path)
    {
        using var browser = backofficeApplicationFactory.CreateBrowser(roles);

        var response = await browser.GetAsync(path, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync(Cancellation);
        html.ShouldContain("class=\"app-shell\"");
        html.ShouldContain("Sign out");
    }

    [Fact]
    public async Task AccessDenied_ShouldBeOpen()
    {
        using var browser = backofficeApplicationFactory.CreateBrowser();

        var response = await browser.GetAsync("/access-denied", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Health_ShouldBeOpenForTheOrchestrator()
    {
        using var browser = backofficeApplicationFactory.CreateBrowser();

        var response = await browser.GetAsync("/health", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_WhenTheRequestHasNoAntiforgeryToken_ShouldBeRefused()
    {
        using var browser = backofficeApplicationFactory.CreateBrowser("fleet-operator");

        var response = await browser.PostAsync("/logout", new FormUrlEncodedContent([]), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
