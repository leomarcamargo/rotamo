using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Rotamo.Backoffice.Authentication.Events;
using Rotamo.Backoffice.Authentication.Options;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Backoffice.Authentication.Configurations;

/// <summary>
/// Configures the sign-in with Keycloak: the authorization code flow with PKCE. The discovery document is read at the
/// internal address and names the public address for the browser; the tokens are kept on the server.
/// </summary>
/// <param name="authenticationOptions">Where the identity provider is.</param>
/// <param name="clientOptions">The identity of the back office as a client of Keycloak.</param>
public sealed class ConfigureOpenIdConnectOptions(
    IOptions<BackofficeAuthenticationOptions> authenticationOptions,
    IOptions<OidcClientOptions> clientOptions) : IConfigureNamedOptions<OpenIdConnectOptions>
{
    /// <inheritdoc />
    public void Configure(
        string? name,
        OpenIdConnectOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (name != OpenIdConnectDefaults.AuthenticationScheme)
            return;

        var authentication = authenticationOptions.Value;
        var client = clientOptions.Value;

        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.MetadataAddress = authentication.MetadataAddress;
        options.RequireHttpsMetadata = authentication.RequireHttpsMetadata;
        options.ClientId = client.ClientId;
        options.ClientSecret = client.ClientSecret;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.ResponseMode = OpenIdConnectResponseMode.Query;
        options.UsePkce = true;

        // The tokens stay in the token store, so the cookie is small and the browser never holds them.
        options.SaveTokens = false;
        options.GetClaimsFromUserInfoEndpoint = false;
        options.MapInboundClaims = false;
        options.CallbackPath = "/signin-oidc";
        options.SignedOutCallbackPath = "/signout-callback-oidc";
        options.SignedOutRedirectUri = "/";
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("profile");
        options.Scope.Add("email");
        options.TokenValidationParameters.NameClaimType = SecurityClaimTypes.Name;
        options.TokenValidationParameters.RoleClaimType = SecurityClaimTypes.Role;
        options.EventsType = typeof(OidcSessionEvents);
    }

    /// <inheritdoc />
    public void Configure(OpenIdConnectOptions options) =>
        Configure(OpenIdConnectDefaults.AuthenticationScheme, options);
}
