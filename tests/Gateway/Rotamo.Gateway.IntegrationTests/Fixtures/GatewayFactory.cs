using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Gateway.IntegrationTests.Fakes;
using Rotamo.Security.TestSupport.Extensions;
using Yarp.ReverseProxy.Forwarder;

namespace Rotamo.Gateway.IntegrationTests.Fixtures;

/// <summary>Hosts the gateway in memory, with the services behind it faked and the tokens of the test issuer trusted.</summary>
public sealed class GatewayFactory : WebApplicationFactory<Program>
{
    /// <summary>Stands in for Accounts, Fleet and Rides.</summary>
    public FakeBackendHandler Backend { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The limits are high, so only the tests of the rate limit reach them.
        builder.UseSetting("Gateway:RateLimiting:UserPermitLimit", "100000");
        builder.UseSetting("Gateway:RateLimiting:IpPermitLimit", "100000");
        builder.UseSetting("Gateway:Cors:AllowedOrigins:0", "http://localhost:5100");
        builder.UseTestAuthentication();
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IForwarderHttpClientFactory>(new FakeForwarderHttpClientFactory(Backend));
            services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() => Backend));
        });
    }
}
