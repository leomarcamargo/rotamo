using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentValidation;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.IntegrationTests.Fakes;

/// <summary>
/// Stands in for the Files service at the HTTP level, so the real client of Accounts is exercised. The files live in a
/// <see cref="FakeFilesClient"/>, which the tests read to see what was stored.
/// </summary>
public sealed class FakeFilesHandler : HttpMessageHandler
{
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web);

    // A fixed moment: the tests do not read when a signed URL expires.
    private static readonly DateTimeOffset _urlsExpireAt = new(2099, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Gets the files that Files holds. Its switches make Files fail.</summary>
    public FakeFilesClient Store { get; } = new();

    /// <summary>Gets the <c>Authorization</c> header of the last request, or <see langword="null"/> when it had none.</summary>
    public string? LastAuthorization { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastAuthorization = request.Headers.Authorization?.ToString();

        if (Store.IsUnavailable)
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        if (Store.RefusesToken)
            return new HttpResponseMessage(HttpStatusCode.Forbidden);

        var segments = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);

        try
        {
            // The routes Accounts calls: POST /api/v1/files, POST /api/v1/files/urls, PUT /api/v1/files/{id}/confirmation,
            // DELETE /api/v1/files/{id} and DELETE /api/v1/files?ownerId=&folder=.
            return (request.Method.Method, segments.Length) switch
            {
                ("POST", 3) => await UploadAsync(request, cancellationToken),
                ("POST", 4) => await UrlsAsync(request, cancellationToken),
                ("PUT", 5) => await ConfirmAsync(Guid.Parse(segments[3]), cancellationToken),
                ("DELETE", 4) => await DeleteAsync(Guid.Parse(segments[3]), cancellationToken),
                ("DELETE", 3) => await DeleteByOwnerAsync(request, cancellationToken),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            };
        }
        catch (ValidationException exception)
        {
            var errors = exception.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());

            return new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = JsonContent.Create(new { errors }),
            };
        }
        catch (DependencyUnavailableException)
        {
            return new HttpResponseMessage(HttpStatusCode.InternalServerError);
        }
    }

    private async Task<HttpResponseMessage> UploadAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var parts = await ReadMultipartAsync(request.Content!, cancellationToken);
        var file = parts["file"];
        using var content = new MemoryStream(file.Content);

        var stored = await Store.UploadAsync(
            parts["folder"].Text,
            Guid.Parse(parts["ownerId"].Text),
            file.FileName ?? "file",
            content,
            cancellationToken);

        return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(stored, options: _jsonSerializerOptions) };
    }

    private async Task<HttpResponseMessage> UrlsAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = await request.Content!.ReadFromJsonAsync<FakeFilesUrlsBody>(_jsonSerializerOptions, cancellationToken);
        var urls = await Store.GetUrlsAsync(body!.FileIds, cancellationToken);

        var answer = urls.Select(url => new { id = url.Key, url = url.Value, expiresAt = _urlsExpireAt });
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(answer, options: _jsonSerializerOptions) };
    }

    private async Task<HttpResponseMessage> ConfirmAsync(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        await Store.ConfirmAsync(fileId, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK);
    }

    private async Task<HttpResponseMessage> DeleteAsync(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        await Store.DeleteAsync(fileId, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.NoContent);
    }

    private async Task<HttpResponseMessage> DeleteByOwnerAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
        await Store.DeleteByOwnerAsync(Guid.Parse(query["ownerId"]!), query["folder"]!, cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.NoContent);
    }

    // A small reader of multipart/form-data. The bytes are read as Latin-1, which keeps every byte as one character, so
    // the content of a file is cut out without a change.
    private static async Task<Dictionary<string, FakeMultipartPart>> ReadMultipartAsync(
        HttpContent content,
        CancellationToken cancellationToken)
    {
        var boundary = content.Headers.ContentType!.Parameters.Single(parameter => parameter.Name == "boundary").Value!.Trim('"');
        var raw = Encoding.Latin1.GetString(await content.ReadAsByteArrayAsync(cancellationToken));
        var parts = new Dictionary<string, FakeMultipartPart>(StringComparer.Ordinal);

        foreach (var section in raw.Split($"--{boundary}", StringSplitOptions.RemoveEmptyEntries))
        {
            var headerEnd = section.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (headerEnd < 0)
                continue;

            var headers = section[..headerEnd];
            var body = section[(headerEnd + 4)..];
            body = body.EndsWith("\r\n", StringComparison.Ordinal) ? body[..^2] : body;

            var name = ValueOf(headers, "name");
            if (name is null)
                continue;

            parts[name] = new FakeMultipartPart(Encoding.Latin1.GetBytes(body), ValueOf(headers, "filename"));
        }

        return parts;
    }

    // The value of a parameter of the Content-Disposition header, quoted or not (.NET leaves a plain name unquoted).
    private static string? ValueOf(
        string headers,
        string key)
    {
        var match = Regex.Match(headers, $"(?<![\\w*]){key}=\"?([^\";\r\n]+)\"?");
        return match.Success ? match.Groups[1].Value : null;
    }
}
