using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Rotamo.Gateway.IntegrationTests.Fakes;

/// <summary>
/// Stands in for every service behind the gateway. It answers 200 to everything, and the OpenAPI document of a service
/// with a minimal document, and records what it received.
/// </summary>
public sealed class FakeBackendHandler : HttpMessageHandler
{
    private const string Document = """{"openapi":"3.1.1","info":{"title":"Fake","version":"1.0"},"servers":[{"url":"http://fake-service"}],"paths":{}}""";

    private readonly ConcurrentQueue<RecordedRequest> _requests = new();

    /// <summary>Gets every request received, oldest first.</summary>
    public IReadOnlyCollection<RecordedRequest> Requests => _requests;

    /// <summary>Gets the last request received, or <see langword="null"/> when there was none.</summary>
    public RecordedRequest? Last => _requests.LastOrDefault();

    /// <summary>Forgets the requests received so far.</summary>
    public void Clear() => _requests.Clear();

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var authorization = request.Headers.Authorization?.ToString();
        string? correlationId = null;

        if (request.Headers.TryGetValues("X-Correlation-Id", out var values))
            correlationId = values.FirstOrDefault();

        _requests.Enqueue(new RecordedRequest(request.Method, request.RequestUri!, authorization, correlationId));

        var isDocument = request.RequestUri!.AbsolutePath == "/openapi/v1.json";
        var content = isDocument ? Document : "ok";

        var mediaType = isDocument ? "application/json" : "text/plain";

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(content, Encoding.UTF8, mediaType),
        });
    }
}
