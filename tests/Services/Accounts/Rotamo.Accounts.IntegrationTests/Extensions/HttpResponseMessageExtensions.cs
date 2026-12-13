using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Extensions;

/// <summary>Reads the answers of the API in tests.</summary>
internal static class HttpResponseMessageExtensions
{
    /// <summary>Checks that the answer is a ProblemDetails with the status and returns its body.</summary>
    /// <param name="response">The response.</param>
    /// <param name="status">The expected status.</param>
    /// <returns>The problem body.</returns>
    public static async Task<JsonElement> ShouldBeProblemAsync(
        this HttpResponseMessage response,
        HttpStatusCode status)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        problem.GetProperty("status").GetInt32().ShouldBe((int)status);
        return problem;
    }

    /// <summary>Reads the body as JSON.</summary>
    /// <param name="response">The response.</param>
    /// <returns>The body.</returns>
    public static Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
