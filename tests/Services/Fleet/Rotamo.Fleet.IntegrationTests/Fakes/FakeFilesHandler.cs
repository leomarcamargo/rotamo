using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Rotamo.Fleet.IntegrationTests.Fakes;

/// <summary>
/// Stands in for the Files service at the HTTP level, so the real client of Fleet is exercised. It keeps the ids of the
/// files it stored, confirmed and deleted, and the switches make it fail.
/// </summary>
public sealed class FakeFilesHandler : HttpMessageHandler
{
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web);

    // A fixed moment: the tests do not read when a signed URL expires.
    private static readonly DateTimeOffset _urlsExpireAt = new(2099, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Gets the files that are stored, by id, with the folder each one was uploaded to.</summary>
    public ConcurrentDictionary<Guid, string> Stored { get; } = new();

    /// <summary>Gets the files that were confirmed.</summary>
    public ConcurrentBag<Guid> Confirmed { get; } = [];

    /// <summary>Gets or sets a value that makes every call answer 503.</summary>
    public bool IsUnavailable { get; set; }

    /// <summary>Gets or sets a value that makes every upload answer 400, as Files does for a file whose bytes are not an image.</summary>
    public bool RefusesTheType { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (IsUnavailable)
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        var segments = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        // The routes Fleet calls: POST /api/v1/files, POST /api/v1/files/urls, PUT /api/v1/files/{id}/confirmation and
        // DELETE /api/v1/files/{id}.
        return (request.Method.Method, segments.Length) switch
        {
            ("POST", 3) => await UploadAsync(request, cancellationToken),
            ("POST", 4) => await UrlsAsync(request, cancellationToken),
            ("PUT", 5) => Confirm(Guid.Parse(segments[3])),
            ("DELETE", 4) => Delete(Guid.Parse(segments[3])),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };
    }

    private async Task<HttpResponseMessage> UploadAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // The body is only read to see that it was sent; the fake does not check the format.
        var body = await request.Content!.ReadAsByteArrayAsync(cancellationToken);
        if (body.Length == 0)
            return new HttpResponseMessage(HttpStatusCode.BadRequest);

        if (RefusesTheType)
        {
            var problem = new { status = 400, errors = new Dictionary<string, string[]> { ["file"] = ["The content is not an allowed type"] } };
            return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = JsonContent.Create(problem, options: _jsonSerializerOptions) };
        }

        var id = Guid.CreateVersion7();
        Stored[id] = "vehicle-images";

        var answer = new { id, folder = "vehicle-images", contentType = "image/png", size = body.Length };
        return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(answer, options: _jsonSerializerOptions) };
    }

    private async Task<HttpResponseMessage> UrlsAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadFromJsonAsync<FakeFilesUrlsBody>(_jsonSerializerOptions, cancellationToken);

        var answer = body!.FileIds
            .Where(Stored.ContainsKey)
            .Select(id => new { id, url = new Uri($"http://files.test/{id}"), expiresAt = _urlsExpireAt });

        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(answer, options: _jsonSerializerOptions) };
    }

    private HttpResponseMessage Confirm(Guid fileId)
    {
        Confirmed.Add(fileId);
        return new HttpResponseMessage(HttpStatusCode.OK);
    }

    private HttpResponseMessage Delete(Guid fileId)
    {
        Stored.TryRemove(fileId, out _);
        return new HttpResponseMessage(HttpStatusCode.NoContent);
    }
}
