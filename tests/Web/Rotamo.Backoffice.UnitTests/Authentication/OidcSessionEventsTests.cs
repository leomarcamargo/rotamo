using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Rotamo.Backoffice.Authentication.Constants;
using Rotamo.Backoffice.Authentication.Events;
using Rotamo.Backoffice.Authentication.Services;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Authentication;

public sealed class OidcSessionEventsTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task TokenValidated_ShouldKeepTheTokensOnTheServerAndOnlyTheSessionKeyInTheCookie()
    {
        var store = new UserTokenStore(_timeProvider);
        var context = NewContext(AccessToken("fleet-operator"), refreshExpiresIn: "1800");

        await new OidcSessionEvents(store, _timeProvider).TokenValidated(context);

        var sessionKey = context.Principal!.FindFirst(SessionClaimTypes.SessionKey)!.Value;
        store.TryGet(sessionKey, out var tokens).ShouldBeTrue();
        tokens!.RefreshToken.ShouldBe("the-refresh-token");
        tokens.AccessTokenExpiresAt.ShouldBe(_timeProvider.GetUtcNow().AddSeconds(300));
        tokens.RefreshTokenExpiresAt.ShouldBe(_timeProvider.GetUtcNow().AddSeconds(1800));
        context.Principal.Claims.ShouldNotContain(claim => claim.Value == "the-refresh-token");
    }

    [Fact]
    public async Task TokenValidated_ShouldTurnTheRealmRolesOfTheAccessTokenIntoRoleClaims()
    {
        var context = NewContext(AccessToken("fleet-operator", "offline_access"), refreshExpiresIn: null);

        await new OidcSessionEvents(new UserTokenStore(_timeProvider), _timeProvider).TokenValidated(context);

        context.Principal!.IsInRole("fleet-operator").ShouldBeTrue();
        context.Principal.IsInRole("offline_access").ShouldBeTrue();
        context.Principal.IsInRole("admin").ShouldBeFalse();
    }

    [Fact]
    public async Task TokenValidated_WhenTwoOperatorsSignIn_ShouldGiveEachItsOwnSession()
    {
        var store = new UserTokenStore(_timeProvider);
        var first = NewContext(AccessToken("admin"), refreshExpiresIn: null);
        var second = NewContext(AccessToken("admin"), refreshExpiresIn: null);
        var events = new OidcSessionEvents(store, _timeProvider);

        await events.TokenValidated(first);
        await events.TokenValidated(second);

        first.Principal!.FindFirst(SessionClaimTypes.SessionKey)!.Value
            .ShouldNotBe(second.Principal!.FindFirst(SessionClaimTypes.SessionKey)!.Value);
    }

    [Fact]
    public async Task SignOut_ShouldSendTheIdTokenOfTheSessionAndForgetIt()
    {
        var store = new UserTokenStore(_timeProvider);
        var events = new OidcSessionEvents(store, _timeProvider);
        var signedIn = NewContext(AccessToken("admin"), refreshExpiresIn: null, idToken: "the-id-token");
        await events.TokenValidated(signedIn);

        var httpContext = new DefaultHttpContext { User = signedIn.Principal! };
        var signOut = new RedirectContext(
            httpContext,
            new AuthenticationScheme("oidc", "oidc", typeof(OpenIdConnectHandler)),
            new OpenIdConnectOptions(),
            new AuthenticationProperties())
        {
            ProtocolMessage = new OpenIdConnectMessage(),
        };

        await events.RedirectToIdentityProviderForSignOut(signOut);

        signOut.ProtocolMessage.IdTokenHint.ShouldBe("the-id-token");
        var sessionKey = signedIn.Principal!.FindFirst(SessionClaimTypes.SessionKey)!.Value;
        store.TryGet(sessionKey, out _).ShouldBeFalse();
    }

    [Fact]
    public async Task SignOut_WhenThereIsNoSession_ShouldLeaveTheMessageAlone()
    {
        var events = new OidcSessionEvents(new UserTokenStore(_timeProvider), _timeProvider);
        var signOut = new RedirectContext(
            new DefaultHttpContext(),
            new AuthenticationScheme("oidc", "oidc", typeof(OpenIdConnectHandler)),
            new OpenIdConnectOptions(),
            new AuthenticationProperties())
        {
            ProtocolMessage = new OpenIdConnectMessage(),
        };

        await events.RedirectToIdentityProviderForSignOut(signOut);

        signOut.ProtocolMessage.IdTokenHint.ShouldBeNull();
    }

    private static string AccessToken(params string[] roles) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object>
            {
                ["realm_access"] = new Dictionary<string, object> { ["roles"] = roles },
            },
        });

    private static TokenValidatedContext NewContext(
        string accessToken,
        string? refreshExpiresIn,
        string? idToken = null)
    {
        var message = new OpenIdConnectMessage
        {
            AccessToken = accessToken,
            RefreshToken = "the-refresh-token",
            ExpiresIn = "300",
            IdToken = idToken,
        };

        if (refreshExpiresIn is not null)
            message.SetParameter("refresh_expires_in", refreshExpiresIn);

        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "operator")], "oidc", "name", "role"));

        return new TokenValidatedContext(
            new DefaultHttpContext(),
            new AuthenticationScheme("oidc", "oidc", typeof(OpenIdConnectHandler)),
            new OpenIdConnectOptions(),
            principal,
            new AuthenticationProperties())
        {
            TokenEndpointResponse = message,
        };
    }
}
