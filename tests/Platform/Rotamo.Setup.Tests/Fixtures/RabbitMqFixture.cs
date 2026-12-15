using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Rotamo.Testing.Containers;
using Testcontainers.RabbitMq;

namespace Rotamo.Setup.Tests.Fixtures;

/// <summary>Starts one RabbitMQ container for all the tests of a class and reads its topology through the management API. Requires Docker.</summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private RabbitMqContainer? _rabbitMqContainer;
    private HttpClient? _httpClient;

    /// <summary>Gets the AMQP connection string of the container.</summary>
    public string ConnectionString => _rabbitMqContainer!.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        _rabbitMqContainer = await RabbitMqContainers.StartAsync();

        _httpClient = new HttpClient
        {
            BaseAddress = new Uri($"http://{_rabbitMqContainer.Hostname}:{_rabbitMqContainer.GetMappedPublicPort(RabbitMqContainers.ManagementPort)}/api/"),
        };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{RabbitMqBuilder.DefaultUsername}:{RabbitMqBuilder.DefaultPassword}"));
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", credentials);
    }

    /// <summary>Reads a list from the management API, such as <c>queues</c> or <c>bindings</c>.</summary>
    /// <param name="path">The path under <c>/api/</c>.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The elements of the JSON array.</returns>
    public async Task<IReadOnlyList<JsonElement>> GetListAsync(
        string path,
        CancellationToken cancellationToken)
    {
        var json = await _httpClient!.GetStringAsync(path, cancellationToken);
        using var document = JsonDocument.Parse(json);

        return [.. document.RootElement.EnumerateArray().Select(element => element.Clone())];
    }

    public async ValueTask DisposeAsync()
    {
        _httpClient?.Dispose();

        if (_rabbitMqContainer is not null)
            await _rabbitMqContainer.DisposeAsync();
    }
}
