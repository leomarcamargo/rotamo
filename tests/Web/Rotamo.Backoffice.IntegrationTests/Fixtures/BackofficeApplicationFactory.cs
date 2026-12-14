using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Rotamo.Backoffice.IntegrationTests.Fixtures;

/// <summary>
/// Hosts the back office in memory. Keycloak is not running: the discovery document is replaced by a fixed one, so a sign-in
/// challenge can be checked, and the roles of a test user come from a header.
/// </summary>
public sealed class BackofficeApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>The authorization endpoint of the fake identity provider.</summary>
    public const string AuthorizationEndpoint = "http://keycloak.test/realms/rotamo/protocol/openid-connect/auth";

    /// <summary>Creates a client that does not follow redirects, so the tests can read them.</summary>
    /// <param name="roles">The roles of the signed-in user, or <see langword="null"/> for an anonymous client.</param>
    /// <returns>The client.</returns>
    public HttpClient CreateBrowser(string? roles = null)
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        if (roles is not null)
            client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RolesHeader, roles);

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Authentication:MetadataAddress", "http://keycloak.test/realms/rotamo/.well-known/openid-configuration");
        builder.UseSetting("Authentication:RequireHttpsMetadata", "false");
        builder.UseSetting("Keycloak:TokenEndpoint", "http://keycloak.test/realms/rotamo/protocol/openid-connect/token");
        builder.UseSetting("Keycloak:ClientId", "rotamo-backoffice");
        builder.UseSetting("Keycloak:ClientSecret", "test-secret");

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, _ => { });

            // The request is authenticated by the test scheme; a forbidden user still goes to the cookie's access denied page.
            services.PostConfigure<AuthenticationOptions>(options => options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName);

            // The framework builds its own configuration manager first, so it is replaced rather than filled in.
            services.PostConfigure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                    new OpenIdConnectConfiguration
                    {
                        Issuer = "http://keycloak.test/realms/rotamo",
                        AuthorizationEndpoint = AuthorizationEndpoint,
                        TokenEndpoint = "http://keycloak.test/realms/rotamo/protocol/openid-connect/token",
                    }));
        });
    }
}
