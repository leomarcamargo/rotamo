using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Rotamo.Backoffice.UnitTests.Fakes;

/// <summary>The last HTTP hop: records every request and answers from a function, so no network is used.</summary>
public sealed class RecordingHttpMessageHandler : HttpMessageHandler
{
    private readonly List<AuthenticationHeaderValue?> _authorizations = [];
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    /// <summary>Initializes a new instance of the <see cref="RecordingHttpMessageHandler"/> class that answers 200 with an empty page.</summary>
    public RecordingHttpMessageHandler()
        : this(_ => JsonResponse(HttpStatusCode.OK, new { items = Array.Empty<object>(), page = 1, pageSize = 20, totalCount = 0 }))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="RecordingHttpMessageHandler"/> class.</summary>
    /// <param name="respond">Builds the answer to a request.</param>
    public RecordingHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

    /// <summary>Gets the <c>Authorization</c> header of each request, in the order they arrived.</summary>
    public IReadOnlyList<AuthenticationHeaderValue?> Authorizations => _authorizations;

    /// <summary>Gets the correlation id header of the last request, or <see langword="null"/>.</summary>
    public string? LastCorrelationId { get; private set; }

    /// <summary>Builds a JSON answer.</summary>
    /// <param name="statusCode">The status.</param>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    public static HttpResponseMessage JsonResponse(
        HttpStatusCode statusCode,
        object body) =>
        new(statusCode) { Content = JsonContent.Create(body) };

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        lock (_authorizations)
        {
            _authorizations.Add(request.Headers.Authorization);
        }

        LastCorrelationId = request.Headers.TryGetValues("X-Correlation-Id", out var values) ? values.First() : null;
        return Task.FromResult(_respond(request));
    }
}
