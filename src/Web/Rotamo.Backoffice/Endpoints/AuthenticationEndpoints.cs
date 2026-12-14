using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rotamo.Backoffice.Authentication.Services;

namespace Rotamo.Backoffice.Endpoints;

/// <summary>The routes that start and end a session. They are the only ones that do not need an operator.</summary>
internal static class AuthenticationEndpoints
{
    /// <summary>Maps <c>/login</c> and <c>/logout</c>.</summary>
    /// <param name="app">The route builder.</param>
    /// <returns>The same route builder, for chaining.</returns>
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/login", Login)
            .AllowAnonymous();

        // Binding the form makes the antiforgery token required: the form of the layout carries it, and the cookie is
        // SameSite Lax.
        app.MapPost("/logout", Logout);

        return app;
    }

    private static ChallengeHttpResult Login(string? returnUrl)
    {
        var properties = new AuthenticationProperties { RedirectUri = ReturnUrls.Sanitize(returnUrl) };
        return TypedResults.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
    }

    private static SignOutHttpResult Logout([FromForm] string? returnUrl)
    {
        // Ends the cookie session and the one in Keycloak, which sends the browser back to the home page. The tokens of the
        // session are forgotten when the sign-out request to Keycloak is built, because it needs the ID token.
        var properties = new AuthenticationProperties { RedirectUri = ReturnUrls.Sanitize(returnUrl) };
        return TypedResults.SignOut(
            properties,
            [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]);
    }
}
