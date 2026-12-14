using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;

namespace Rotamo.Keycloak.IntegrationTests.Fixtures;

/// <summary>Builds the Keycloak project image of the repository and starts it with test client secrets. Requires Docker.</summary>
public sealed class KeycloakFixture : IAsyncLifetime
{
    private const string AdminUser = "admin";
    private const string AdminPassword = "Admin-Test-1";

    private IFutureDockerImage? _image;
    private IContainer? _container;

    public static IReadOnlyList<string> Clients { get; } =
    [
        "accounts",
        "files",
        "fleet",
        "rides",
        "billing",
        "payments",
        "notifications",
        "simulator",
        "backoffice"
    ];

    public HttpClient HttpClient { get; private set; } = new();

    public static string SecretOf(string client) => $"test-{client}-secret";

    public async ValueTask InitializeAsync()
    {
        var repositoryRoot = FindRepositoryRoot();

        _image = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(Path.Combine(repositoryRoot, "infra", "keycloak"))
            .WithDockerfile("Dockerfile")
            .WithDeleteIfExists(false)
            .Build();

        await _image.CreateAsync(TestContext.Current.CancellationToken);

        var builder = new ContainerBuilder(_image)
            .WithPortBinding(8080, true)
            .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", AdminUser)
            .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", AdminPassword)
            .WithCommand("start-dev", "--import-realm")
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(8080).ForPath("/realms/rotamo")));

        foreach (var client in Clients)
        {
            builder = builder.WithEnvironment($"KEYCLOAK_CLIENT_{client.ToUpperInvariant()}_SECRET", SecretOf(client));
        }

        _container = builder.Build();
        await _container.StartAsync(TestContext.Current.CancellationToken);

        HttpClient = new HttpClient { BaseAddress = new Uri($"http://localhost:{_container.GetMappedPublicPort(8080)}") };
    }

    public async ValueTask DisposeAsync()
    {
        HttpClient.Dispose();

        if (_container is not null)
            await _container.DisposeAsync();
    }

    /// <summary>Asks for a client credentials token.</summary>
    /// <param name="client">The service name, without the <c>rotamo-</c> prefix.</param>
    /// <param name="scopes">The scopes separated by spaces, or <c>null</c> to ask for none.</param>
    /// <param name="secret">The client secret; the secret of the client when <c>null</c>.</param>
    public Task<HttpResponseMessage> RequestTokenAsync(
        string client,
        string? scopes,
        string? secret = null)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = $"rotamo-{client}",
            ["client_secret"] = secret ?? SecretOf(client)
        };

        if (scopes is not null)
            form["scope"] = scopes;

        return HttpClient.PostAsync(
            "/realms/rotamo/protocol/openid-connect/token",
            new FormUrlEncodedContent(form),
            TestContext.Current.CancellationToken);
    }

    public async Task<AccessToken> GetTokenAsync(
        string client,
        string? scopes)
    {
        using var response = await RequestTokenAsync(client, scopes);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return AccessToken.Parse(body.GetProperty("access_token").GetString()!);
    }

    /// <summary>
    /// Signs in the way a browser does: asks for the sign-in page of a client, posts the credentials to its form and stops at
    /// the redirect, which carries the code.
    /// </summary>
    /// <param name="clientId">The full client id.</param>
    /// <param name="redirectUri">The redirect address of the request.</param>
    /// <param name="pkce">The PKCE pair of the request.</param>
    /// <param name="username">The user name.</param>
    /// <param name="password">The password.</param>
    /// <returns>
    /// The answer to the form (a 302 to the redirect address with the code), or the answer to the sign-in page when Keycloak
    /// refuses the request.
    /// </returns>
    public async Task<HttpResponseMessage> SignInAsync(
        string clientId,
        string redirectUri,
        PkcePair pkce,
        string username,
        string password)
    {
        using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
        using var browser = new HttpClient(handler) { BaseAddress = HttpClient.BaseAddress };

        var query = $"client_id={clientId}&response_type=code&scope=openid&state=test&redirect_uri={Uri.EscapeDataString(redirectUri)}"
            + $"&code_challenge={pkce.Challenge}&code_challenge_method=S256";
        var page = await browser.GetAsync($"/realms/rotamo/protocol/openid-connect/auth?{query}", TestContext.Current.CancellationToken);

        if (page.StatusCode != HttpStatusCode.OK)
            return page;

        var html = await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var action = Regex.Match(html, "<form[^>]*id=\"kc-form-login\"[^>]*action=\"([^\"]*)\"", RegexOptions.Singleline);
        if (!action.Success)
            throw new InvalidOperationException("The sign-in form of Keycloak was not found.");

        // Keycloak marks its cookies Secure even on http://localhost, which a cookie container refuses, so they are sent by hand.
        var cookies = string.Join("; ", page.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
        using var request = new HttpRequestMessage(HttpMethod.Post, WebUtility.HtmlDecode(action.Groups[1].Value))
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["username"] = username, ["password"] = password }),
        };
        request.Headers.Add("Cookie", cookies);

        return await browser.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>Exchanges the code of a sign-in for tokens.</summary>
    /// <param name="clientId">The full client id.</param>
    /// <param name="clientSecret">The secret of a confidential client, <see langword="null"/> for a public one.</param>
    /// <param name="redirectUri">The redirect address of the sign-in request.</param>
    /// <param name="code">The code that came back.</param>
    /// <param name="codeVerifier">The PKCE verifier.</param>
    /// <returns>The answer of the token endpoint.</returns>
    public Task<HttpResponseMessage> ExchangeCodeAsync(
        string clientId,
        string? clientSecret,
        string redirectUri,
        string code,
        string codeVerifier)
    {
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["redirect_uri"] = redirectUri,
            ["code"] = code,
            ["code_verifier"] = codeVerifier
        };

        if (clientSecret is not null)
            form["client_secret"] = clientSecret;

        return HttpClient.PostAsync(
            "/realms/rotamo/protocol/openid-connect/token",
            new FormUrlEncodedContent(form),
            TestContext.Current.CancellationToken);
    }

    /// <summary>Reads a client of the realm through the admin API.</summary>
    /// <param name="clientId">The full client id.</param>
    public async Task<JsonElement> GetClientAsync(string clientId)
    {
        var tokenResponse = await HttpClient.PostAsync(
            "/realms/master/protocol/openid-connect/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "password",
                ["client_id"] = "admin-cli",
                ["username"] = AdminUser,
                ["password"] = AdminPassword
            }),
            TestContext.Current.CancellationToken);
        var tokenBody = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/admin/realms/rotamo/clients?clientId={clientId}");
        request.Headers.Authorization = new("Bearer", tokenBody.GetProperty("access_token").GetString());

        using var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);
        var clients = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        return clients[0].Clone();
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Rotamo.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new InvalidOperationException("Rotamo.slnx was not found above the test output.");
    }
}
