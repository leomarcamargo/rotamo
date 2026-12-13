using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Rotamo.Security.TestSupport.Tokens;

namespace Rotamo.Security.TestSupport.Extensions;

/// <summary>Makes an API under test trust the tokens of <see cref="TestTokenIssuer"/>.</summary>
public static class TestAuthenticationExtensions
{
    /// <summary>
    /// Sets the authentication settings and replaces the discovery document of Keycloak with the test signing key. The
    /// audience stays the one of the API.
    /// </summary>
    /// <param name="builder">The web host builder of the factory.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IWebHostBuilder UseTestAuthentication(this IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseSetting("Authentication:MetadataAddress", TestTokenIssuer.MetadataAddress);
        builder.UseSetting("Authentication:ValidIssuer", TestTokenIssuer.Issuer);

        return builder.ConfigureServices(services =>
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = TestTokenIssuer.Issuer };
                configuration.SigningKeys.Add(TestTokenIssuer.SigningKey);
                options.Configuration = configuration;
            }));
    }
}
