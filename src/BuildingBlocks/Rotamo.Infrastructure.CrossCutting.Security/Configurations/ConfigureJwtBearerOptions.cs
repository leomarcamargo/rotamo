using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Services;

namespace Rotamo.Infrastructure.CrossCutting.Security.Configurations;

/// <summary>
/// Configures the JWT validation from <see cref="JwtAuthenticationOptions"/>: metadata from the internal address, the
/// public issuer and the audience of the API. HTTPS metadata is required unless it is turned off by the settings or the host is Development.
/// </summary>
/// <param name="authenticationOptions">The validation settings.</param>
/// <param name="hostEnvironment">The host environment.</param>
internal sealed class ConfigureJwtBearerOptions(
    IOptions<JwtAuthenticationOptions> authenticationOptions,
    IHostEnvironment hostEnvironment) : IConfigureNamedOptions<JwtBearerOptions>
{
    public void Configure(JwtBearerOptions options) => Configure(JwtBearerDefaults.AuthenticationScheme, options);

    public void Configure(
        string? name,
        JwtBearerOptions options)
    {
        if (name != JwtBearerDefaults.AuthenticationScheme)
            return;

        var settings = authenticationOptions.Value;

        options.MetadataAddress = settings.MetadataAddress;
        options.RequireHttpsMetadata = settings.RequireHttpsMetadata && !hostEnvironment.IsDevelopment();

        // Claims keep the names of the token (sub, azp, scope) instead of the legacy WS-* names.
        options.MapInboundClaims = false;
        options.TokenValidationParameters.ValidIssuer = settings.ValidIssuer;
        options.TokenValidationParameters.ValidAudiences = settings.AcceptedAudiences;
        options.TokenValidationParameters.NameClaimType = SecurityClaimTypes.Subject;
        options.TokenValidationParameters.RoleClaimType = SecurityClaimTypes.Role;

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                RealmRoleClaimsMapper.Map(context.Principal);
                return Task.CompletedTask;
            },
        };
    }
}
