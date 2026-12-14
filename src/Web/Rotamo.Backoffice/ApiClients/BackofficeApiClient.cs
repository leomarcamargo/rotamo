using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.Backoffice.ApiClients.Exceptions;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Constants;

namespace Rotamo.Backoffice.ApiClients;

/// <summary>
/// The common part of the typed clients. Every request carries the session of the circuit, which the token handler turns
/// into the access token, and an error answer becomes an <see cref="ApiException"/> with a readable message.
/// </summary>
/// <param name="httpClient">The client pointed at one API.</param>
/// <param name="currentUserSession">The session of the circuit that uses the client.</param>
public abstract class BackofficeApiClient(
    HttpClient httpClient,
    ICurrentUserSession currentUserSession)
{
    private static readonly JsonSerializerOptions _jsonSerializerOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Sends a request without a body and reads the answer.</summary>
    /// <typeparam name="T">The type of the answer.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="uri">The relative address.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    protected Task<T> SendAsync<T>(
        HttpMethod method,
        string uri,
        CancellationToken cancellationToken) =>
        SendAsync<T>(method, uri, content: null, cancellationToken);

    /// <summary>Sends a request with a JSON body and reads the answer.</summary>
    /// <typeparam name="T">The type of the answer.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="uri">The relative address.</param>
    /// <param name="body">The body, sent as JSON.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    protected Task<T> SendJsonAsync<T>(
        HttpMethod method,
        string uri,
        object body,
        CancellationToken cancellationToken) =>
        SendAsync<T>(method, uri, JsonContent.Create(body, options: _jsonSerializerOptions), cancellationToken);

    /// <summary>Sends a request with any body and reads the answer.</summary>
    /// <typeparam name="T">The type of the answer.</typeparam>
    /// <param name="method">The HTTP method.</param>
    /// <param name="uri">The relative address.</param>
    /// <param name="content">The body, or <see langword="null"/> for none.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The answer.</returns>
    protected async Task<T> SendAsync<T>(
        HttpMethod method,
        string uri,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, new Uri(uri, UriKind.Relative)) { Content = content };

        if (currentUserSession.SessionKey is { } sessionKey)
            request.Options.Set(SessionRequestOptions.SessionKey, sessionKey);

        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw await ToExceptionAsync(response, cancellationToken);

        var body = await response.Content.ReadFromJsonAsync<T>(_jsonSerializerOptions, cancellationToken);
        return body ?? throw new ApiException(response.StatusCode, "The service answered without data.");
    }

    private static async Task<ApiException> ToExceptionAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session is not accepted by the service. Sign in again.",
            HttpStatusCode.Forbidden => "You are not allowed to do this.",
            HttpStatusCode.NotFound => "It was not found. It may have been removed.",
            HttpStatusCode.RequestEntityTooLarge => "The file is too large.",
            HttpStatusCode.ServiceUnavailable => "A service this action needs did not answer. Try again shortly.",
            _ => null,
        };

        var detail = await ReadProblemAsync(response, cancellationToken);

        return new ApiException(
            response.StatusCode,
            detail ?? message ?? $"The service answered {(int)response.StatusCode}.");
    }

    // The validation errors are the most useful text; otherwise the title or detail of the problem is.
    private static async Task<string?> ReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonSerializerOptions, cancellationToken);

            if (problem.ValueKind != JsonValueKind.Object)
                return null;

            var hasErrors = problem.TryGetProperty("errors", out var errors);
            if (hasErrors && errors.ValueKind == JsonValueKind.Object)
            {
                var messages = errors.EnumerateObject()
                    .SelectMany(field => field.Value.EnumerateArray().Select(message => message.GetString()))
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .ToList();

                if (messages.Count > 0)
                    return string.Join(" ", messages);
            }

            var hasDetail = problem.TryGetProperty("detail", out var detail);
            var detailText = hasDetail ? detail.GetString() : null;
            if (!string.IsNullOrWhiteSpace(detailText))
                return detailText;

            return problem.TryGetProperty("title", out var title) ? title.GetString() : null;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }
}
