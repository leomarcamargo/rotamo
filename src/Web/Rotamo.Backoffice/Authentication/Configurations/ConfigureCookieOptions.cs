using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Options;
using Rotamo.Backoffice.Authentication.Events;
using Rotamo.Backoffice.Authentication.Options;

namespace Rotamo.Backoffice.Authentication.Configurations;

/// <summary>Configures the sign-in cookie, with the options of the back office.</summary>
/// <param name="options">The settings of the authentication.</param>
public sealed class ConfigureCookieOptions(IOptions<BackofficeAuthenticationOptions> options)
    : IConfigureNamedOptions<CookieAuthenticationOptions>
{
    /// <inheritdoc />
    public void Configure(
        string? name,
        CookieAuthenticationOptions cookieOptions)
    {
        ArgumentNullException.ThrowIfNull(cookieOptions);

        if (name != CookieAuthenticationDefaults.AuthenticationScheme)
            return;

        cookieOptions.Cookie.Name = ".Rotamo.Backoffice";
        cookieOptions.Cookie.HttpOnly = true;

        // The sign-in comes back from Keycloak with a top-level GET, which Lax allows; a POST from another site is not.
        cookieOptions.Cookie.SameSite = SameSiteMode.Lax;
        cookieOptions.ExpireTimeSpan = options.Value.SessionLifetime;
        cookieOptions.SlidingExpiration = false;
        cookieOptions.LoginPath = "/login";
        cookieOptions.AccessDeniedPath = "/access-denied";
        cookieOptions.EventsType = typeof(SessionCookieEvents);
    }

    /// <inheritdoc />
    public void Configure(CookieAuthenticationOptions cookieOptions) =>
        Configure(CookieAuthenticationDefaults.AuthenticationScheme, cookieOptions);
}
