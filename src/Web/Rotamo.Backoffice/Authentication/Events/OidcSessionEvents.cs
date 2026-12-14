using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.JsonWebTokens;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Constants;
using Rotamo.Backoffice.Authentication.Models;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Services;

namespace Rotamo.Backoffice.Authentication.Events;

/// <summary>
/// Completes the sign-in. The tokens stay on the server, in the <see cref="IUserTokenStore"/>, and the cookie carries
/// only the claims and the key of the session. The roles come from the access token, where Keycloak puts them.
/// </summary>
/// <param name="userTokenStore">The tokens of the sessions.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class OidcSessionEvents(
    IUserTokenStore userTokenStore,
    TimeProvider timeProvider) : OpenIdConnectEvents
{
    // Keycloak sends refresh_expires_in; the default only matters for a provider that does not.
    private static readonly TimeSpan _defaultRefreshLifetime = TimeSpan.FromMinutes(30);

    /// <inheritdoc />
    public override Task TokenValidated(TokenValidatedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var response = context.TokenEndpointResponse
            ?? throw new InvalidOperationException("The sign-in finished without a token response.");

        var principal = context.Principal
            ?? throw new InvalidOperationException("The sign-in finished without a principal.");

        var identity = principal.Identities.First();
        AddRealmRoles(identity, response.AccessToken);

        var sessionKey = Guid.CreateVersion7().ToString("N");
        identity.AddClaim(new Claim(SessionClaimTypes.SessionKey, sessionKey));

        var now = timeProvider.GetUtcNow();
        userTokenStore.Save(
            sessionKey,
            new UserTokens(
                response.AccessToken,
                response.RefreshToken,
                now.AddSeconds(ReadSeconds(response.ExpiresIn, 60)),
                now.Add(ReadRefreshLifetime(response.GetParameter("refresh_expires_in"))),
                response.IdToken ?? string.Empty));

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override Task RedirectToIdentityProviderForSignOut(RedirectContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Keycloak refuses a sign-out that names a post-logout address without the ID token of the session. The
        // tokens are forgotten here, once the hint is taken, and not before.
        var sessionKey = context.HttpContext.User.FindFirst(SessionClaimTypes.SessionKey)?.Value;
        if (sessionKey is null)
            return Task.CompletedTask;

        var isKnown = userTokenStore.TryGet(sessionKey, out var tokens);
        if (isKnown && !string.IsNullOrEmpty(tokens!.IdToken))
            context.ProtocolMessage.IdTokenHint = tokens.IdToken;

        userTokenStore.Remove(sessionKey);

        return Task.CompletedTask;
    }

    private static void AddRealmRoles(
        ClaimsIdentity identity,
        string accessToken)
    {
        var token = new JsonWebTokenHandler().ReadJsonWebToken(accessToken);

        var hasRealmAccess = token.TryGetPayloadValue<JsonElement>(SecurityClaimTypes.RealmAccess, out var realmAccess);
        if (hasRealmAccess)
            identity.AddClaim(new Claim(SecurityClaimTypes.RealmAccess, realmAccess.GetRawText()));

        RealmRoleClaimsMapper.Map(new ClaimsPrincipal(identity));
    }

    private static TimeSpan ReadRefreshLifetime(string? seconds) =>
        string.IsNullOrEmpty(seconds) ? _defaultRefreshLifetime : TimeSpan.FromSeconds(ReadSeconds(seconds, 1800));

    private static double ReadSeconds(
        string? value,
        double fallback) =>
        double.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) ? seconds : fallback;
}
