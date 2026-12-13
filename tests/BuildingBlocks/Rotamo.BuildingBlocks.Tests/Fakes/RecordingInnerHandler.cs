using System.Net;

namespace Rotamo.BuildingBlocks.Tests.Fakes;

/// <summary>Ends a handler chain: records the <c>Authorization</c> header it received and answers 200.</summary>
public sealed class RecordingInnerHandler : HttpMessageHandler
{
    public string? Authorization { get; private set; }

    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Authorization = request.Headers.Authorization?.ToString();
        return Task.FromResult(new HttpResponseMessage(StatusCode));
    }
}
