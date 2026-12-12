using System.Net;
using System.Net.Http.Json;

namespace Rotamo.BuildingBlocks.Tests.Fakes;

/// <summary>Answers the token endpoint with a new token per call and records what was posted.</summary>
public sealed class StubTokenEndpointHandler : HttpMessageHandler
{
    private int _calls;

    /// <summary>Gets or sets the lifetime, in seconds, of the tokens it issues.</summary>
    public int ExpiresInSeconds { get; set; } = 300;

    /// <summary>Gets or sets the status code of the answer.</summary>
    public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

    /// <summary>Gets how many requests arrived.</summary>
    public int Calls => Volatile.Read(ref _calls);

    /// <summary>Gets the form fields of the last request.</summary>
    public Dictionary<string, string> LastForm { get; private set; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var call = Interlocked.Increment(ref _calls);
        var body = await request.Content!.ReadAsStringAsync(cancellationToken);
        LastForm = body.Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1].Replace('+', ' ')));

        return new HttpResponseMessage(StatusCode)
        {
            Content = JsonContent.Create(new { access_token = $"token-{call}", expires_in = ExpiresInSeconds }),
        };
    }
}
