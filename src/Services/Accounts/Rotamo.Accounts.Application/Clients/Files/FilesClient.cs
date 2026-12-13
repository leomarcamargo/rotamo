using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentValidation;
using FluentValidation.Results;
using Rotamo.Accounts.Application.Clients.Files.Models;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;

namespace Rotamo.Accounts.Application.Clients.Files;

/// <summary>
/// The HTTP implementation of <see cref="IFilesClient"/>. Handlers depend on the interface, never on this class.
/// </summary>
/// <param name="httpClient">The client pointed at the Files service.</param>
public sealed class FilesClient(HttpClient httpClient) : IFilesClient
{
    private const string FilesUri = "/api/v1/files";

    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web);

    /// <inheritdoc />
    public async Task<FileResponse> UploadAsync(
        string folder,
        Guid ownerId,
        string fileName,
        Stream content,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentNullException.ThrowIfNull(content);

        using var fileContent = new StreamContent(content);
        using var form = new MultipartFormDataContent
        {
            { new StringContent(folder), "folder" },
            { new StringContent(ownerId.ToString()), "ownerId" },
        };

        // Files detects the real type from the bytes, so the declared one is only a placeholder.
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(fileContent, "file", fileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(FilesUri, UriKind.Relative))
        {
            Content = form,
        }.WithTokenScope(Audiences.FilesApi, Scopes.FilesWrite);

        using var response = await SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest)
            throw await ValidationFailureAsync(response, cancellationToken);

        if (response.StatusCode == HttpStatusCode.RequestEntityTooLarge)
            throw new ValidationException([new ValidationFailure("file", "The file is too large")]);

        EnsureSuccess(response, "stored a file");
        var body = await response.Content.ReadFromJsonAsync<FileResponse>(_jsonSerializerOptions, cancellationToken);

        return body ?? throw new DependencyUnavailableException("Files answered without the stored file");
    }

    /// <inheritdoc />
    public async Task ConfirmAsync(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        var uri = new Uri($"{FilesUri}/{fileId}/confirmation", UriKind.Relative);
        using var request = new HttpRequestMessage(HttpMethod.Put, uri)
            .WithTokenScope(Audiences.FilesApi, Scopes.FilesWrite);

        using var response = await SendAsync(request, cancellationToken);
        EnsureSuccess(response, "confirmed a file");
    }

    /// <inheritdoc />
    public async Task DeleteAsync(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        var uri = new Uri($"{FilesUri}/{fileId}", UriKind.Relative);
        using var request = new HttpRequestMessage(HttpMethod.Delete, uri)
            .WithTokenScope(Audiences.FilesApi, Scopes.FilesDelete);

        using var response = await SendAsync(request, cancellationToken);

        // A file that is not there is what the caller wanted, so a repeated deletion is not an error.
        if (response.StatusCode == HttpStatusCode.NotFound)
            return;

        EnsureSuccess(response, "deleted a file");
    }

    /// <inheritdoc />
    public async Task DeleteByOwnerAsync(
        Guid ownerId,
        string folder,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        var uri = new Uri($"{FilesUri}?ownerId={ownerId}&folder={Uri.EscapeDataString(folder)}", UriKind.Relative);
        using var request = new HttpRequestMessage(HttpMethod.Delete, uri)
            .WithTokenScope(Audiences.FilesApi, Scopes.FilesDelete);

        using var response = await SendAsync(request, cancellationToken);
        EnsureSuccess(response, "deleted the files of an owner");
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, Uri>> GetUrlsAsync(
        IReadOnlyCollection<Guid> fileIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileIds);

        if (fileIds.Count == 0)
            return new Dictionary<Guid, Uri>();

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri($"{FilesUri}/urls", UriKind.Relative))
        {
            Content = JsonContent.Create(new FileUrlsRequest([.. fileIds]), options: _jsonSerializerOptions),
        }.WithTokenScope(Audiences.FilesApi, Scopes.FilesRead);

        using var response = await SendAsync(request, cancellationToken);
        EnsureSuccess(response, "signed the URLs");

        var body = await response.Content
            .ReadFromJsonAsync<List<FileUrlResponse>>(_jsonSerializerOptions, cancellationToken);

        return (body ?? []).ToDictionary(fileUrl => fileUrl.Id, fileUrl => fileUrl.Url);
    }

    // What means that Files did not answer: a refused connection, a timeout, and what the resilience handler throws when
    // it gives up (a timeout or an open circuit, whose types live in the Polly namespaces). Anything else is a bug in the
    // caller and is not hidden as an outage.
    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.SendAsync(request, cancellationToken);
        }
        catch (Exception exception) when (IsOutage(exception, cancellationToken))
        {
            throw new DependencyUnavailableException("The Files service did not answer. Try again shortly", exception);
        }
    }

    private static bool IsOutage(
        Exception exception,
        CancellationToken cancellationToken) =>
        exception is HttpRequestException or TimeoutException ||
        (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested) ||
        exception.GetType().Namespace?.StartsWith("Polly", StringComparison.Ordinal) == true;

    // A refused token is a configuration problem, not a failure of Files: the message names it so the log is not just
    // "403 (Forbidden)".
    private static void EnsureSuccess(
        HttpResponseMessage response,
        string action)
    {
        var refused = response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden;
        if (refused)
        {
            throw new HttpRequestException(
                $"Files refused the token of Accounts ({(int)response.StatusCode}). Check the audience, the scopes and the client of 'rotamo-accounts' in Keycloak, and the folders it may write.",
                inner: null,
                response.StatusCode);
        }

        if (!response.IsSuccessStatusCode)
            throw new DependencyUnavailableException($"Files answered {(int)response.StatusCode} when Accounts {action}");
    }

    private static async Task<ValidationException> ValidationFailureAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var problem = await ReadProblemAsync(response, cancellationToken);

        var failures = (problem?.Errors ?? new Dictionary<string, string[]>())
            .SelectMany(field => field.Value.Select(message => new ValidationFailure(field.Key, message)))
            .ToList();

        if (failures.Count == 0)
            failures.Add(new ValidationFailure("file", "The file was refused"));

        return new ValidationException(failures);
    }

    // A 400 that did not come from Files (a proxy page, an empty body) has no problem details to read.
    private static async Task<FilesValidationProblem?> ReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<FilesValidationProblem>(_jsonSerializerOptions, cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            return null;
        }
    }
}
