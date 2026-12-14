using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Options;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Configurations;
using Rotamo.Backoffice.Authentication.Events;
using Rotamo.Backoffice.Authentication.Handlers;
using Rotamo.Backoffice.Authentication.Options;
using Rotamo.Backoffice.Authentication.Services;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Backoffice.Authentication.Extensions;

/// <summary>Registration of the sign-in, the token forwarding and the authorization of the back office.</summary>
public static class BackofficeAuthenticationExtensions
{
    /// <summary>
    /// Adds the cookie and OpenID Connect sign-in, the per-circuit session, the token store and refresh, and the policy
    /// that only fleet operators and administrators pass. The pages require it as a group (see <c>Program.cs</c>); a page
    /// that must be open, such as the error page, says so with <c>[AllowAnonymous]</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddBackofficeAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<BackofficeAuthenticationOptions>()
            .BindConfiguration(BackofficeAuthenticationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<OidcClientOptions>()
            .BindConfiguration(OidcClientOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IUserTokenStore, UserTokenStore>();
        services.AddSingleton<IUserAccessTokenProvider, UserAccessTokenProvider>();
        services.AddSingleton<ITokenRefresher, KeycloakTokenRefresher>();
        services.AddHttpClient(KeycloakTokenRefresher.HttpClientName);

        // One session per circuit, found by the circuit handler when the circuit opens.
        services.AddScoped<ICurrentUserSession, CurrentUserSession>();
        services.AddScoped<CircuitHandler, UserSessionCircuitHandler>();
        services.AddTransient<UserTokenHandler>();

        services.AddTransient<SessionCookieEvents>();
        services.AddTransient<OidcSessionEvents>();
        services.ConfigureOptions<ConfigureCookieOptions>();
        services.ConfigureOptions<ConfigureOpenIdConnectOptions>();

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;

                // Without this a forbidden operator would be challenged again, because forbid falls back to the challenge
                // scheme. The cookie sends them to the access denied page instead.
                options.DefaultForbidScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie()
            .AddOpenIdConnect();

        var operatorPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireRole(Roles.FleetOperator, Roles.Admin)
            .Build();

        services.AddAuthorizationBuilder()
            .AddPolicy(SecurityPolicies.Operator, operatorPolicy);

        services.AddCascadingAuthenticationState();

        return services;
    }
}
