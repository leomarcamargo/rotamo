namespace Rotamo.Backoffice.UnitTests.Fakes;

/// <summary>Creates clients over one handler, so the code under test reaches no network.</summary>
/// <param name="handler">The handler every client uses.</param>
public sealed class FakeHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}
