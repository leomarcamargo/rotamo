using System.Net;
using System.Text;

namespace Rotamo.Rides.UnitTests.Fakes;

/// <summary>Answers every request with one status code and one JSON body.</summary>
/// <param name="statusCode">The status code of every answer.</param>
/// <param name="json">The JSON body of every answer.</param>
public sealed class StubBodyHandler(
    HttpStatusCode statusCode,
    string json) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        });
}
