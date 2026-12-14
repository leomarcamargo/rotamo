using Yarp.ReverseProxy.Forwarder;

namespace Rotamo.Gateway.IntegrationTests.Fakes;

/// <summary>Makes the proxy send its requests to a <see cref="FakeBackendHandler"/> instead of the network.</summary>
/// <param name="fakeBackendHandler">The fake that answers for every service.</param>
public sealed class FakeForwarderHttpClientFactory(FakeBackendHandler fakeBackendHandler) : IForwarderHttpClientFactory
{
    /// <inheritdoc />
    public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) => new(fakeBackendHandler, disposeHandler: false);
}
