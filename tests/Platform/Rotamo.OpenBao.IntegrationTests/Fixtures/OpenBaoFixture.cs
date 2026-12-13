using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Images;

namespace Rotamo.OpenBao.IntegrationTests.Fixtures;

/// <summary>Builds the OpenBao project image of the repository and starts it with test values. Requires Docker.</summary>
public sealed class OpenBaoFixture : IAsyncLifetime
{
    private const string RootToken = "test-root-token";

    private IFutureDockerImage? _image;
    private IContainer? _container;

    public static IReadOnlyList<string> Services { get; } =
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

    public static string ClientSecretOf(string service) => $"test-{service}-client-secret";

    public static string SecretIdOf(string service) => $"test-{service}-secret-id";

    public async ValueTask InitializeAsync()
    {
        var repositoryRoot = FindRepositoryRoot();

        _image = new ImageFromDockerfileBuilder()
            .WithDockerfileDirectory(Path.Combine(repositoryRoot, "infra", "openbao"))
            .WithDockerfile("Dockerfile")
            .WithDeleteIfExists(false)
            .Build();

        await _image.CreateAsync(TestContext.Current.CancellationToken);

        var builder = new ContainerBuilder(_image)
            .WithPortBinding(8200, true)
            .WithEnvironment("BAO_DEV_ROOT_TOKEN_ID", RootToken)
            .WithWaitStrategy(Wait.ForUnixContainer()
                .UntilHttpRequestIsSucceeded(request => request.ForPort(8200).ForPath("/v1/sys/health")));

        foreach (var service in Services)
        {
            builder = builder
                .WithEnvironment($"KEYCLOAK_CLIENT_{service.ToUpperInvariant()}_SECRET", ClientSecretOf(service))
                .WithEnvironment($"OPENBAO_APPROLE_{service.ToUpperInvariant()}_SECRET_ID", SecretIdOf(service));
        }

        _container = builder.Build();
        await _container.StartAsync(TestContext.Current.CancellationToken);

        HttpClient = new HttpClient { BaseAddress = new Uri($"http://localhost:{_container.GetMappedPublicPort(8200)}") };

        await WaitForSeedAsync();
    }

    public async ValueTask DisposeAsync()
    {
        HttpClient.Dispose();

        if (_container is not null)
            await _container.DisposeAsync();
    }

    /// <summary>Logs in with the AppRole of a service.</summary>
    /// <param name="service">The service name.</param>
    /// <param name="secretId">The secret id; the one of the service when <c>null</c>.</param>
    public Task<HttpResponseMessage> LoginAsync(
        string service,
        string? secretId = null)
    {
        return HttpClient.PostAsJsonAsync(
            "/v1/auth/approle/login",
            new { role_id = $"rotamo-{service}", secret_id = secretId ?? SecretIdOf(service) },
            TestContext.Current.CancellationToken);
    }

    /// <summary>Logs in with the AppRole of a service and returns the client token.</summary>
    /// <param name="service">The service name.</param>
    public async Task<string> GetTokenAsync(string service)
    {
        using var response = await LoginAsync(service);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return body.GetProperty("auth").GetProperty("client_token").GetString()!;
    }

    /// <summary>Reads a KV v2 secret with a token.</summary>
    /// <param name="token">The client token.</param>
    /// <param name="path">The path below <c>secret/data/</c>.</param>
    public async Task<HttpResponseMessage> ReadSecretAsync(
        string token,
        string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/v1/secret/data/{path}");
        request.Headers.Add("X-Vault-Token", token);

        return await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);
    }

    // The seed runs after the server answers and writes the sample secret last.
    private async Task WaitForSeedAsync()
    {
        var deadline = DateTime.UtcNow.AddSeconds(60);

        while (DateTime.UtcNow < deadline)
        {
            using var response = await ReadSecretAsync(RootToken, "rotamo/sample/example");
            if (response.StatusCode == HttpStatusCode.OK)
                return;

            await Task.Delay(500, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The OpenBao seed did not finish within 60 seconds.");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Rotamo.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new InvalidOperationException("Rotamo.slnx was not found above the test output.");
    }
}
