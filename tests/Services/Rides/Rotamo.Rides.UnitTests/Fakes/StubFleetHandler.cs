using System.Net;

namespace Rotamo.Rides.UnitTests.Fakes;

/// <summary>Answers every request with one status code.</summary>
/// <param name="statusCode">The status code of every answer.</param>
public sealed class StubFleetHandler(HttpStatusCode statusCode) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken) =>
        Task.FromResult(new HttpResponseMessage(statusCode));
}
