using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Constants;

namespace Rotamo.Backoffice.Authentication.Events;

/// <summary>
/// Refuses a sign-in cookie whose session the back office no longer knows: the server was restarted, the operator signed
/// out elsewhere or the refresh token ran out. Without the tokens the back office could not call any API for the operator.
/// </summary>
/// <param name="userTokenStore">The tokens of the sessions.</param>
/// <param name="timeProvider">The clock.</param>
public sealed class SessionCookieEvents(
    IUserTokenStore userTokenStore,
    TimeProvider timeProvider) : CookieAuthenticationEvents
{
    /// <inheritdoc />
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var sessionKey = context.Principal?.FindFirst(SessionClaimTypes.SessionKey)?.Value;
        var now = timeProvider.GetUtcNow();
        var isKnown = userTokenStore.TryGet(sessionKey ?? string.Empty, out var tokens);
        var isAlive = isKnown && tokens!.RefreshTokenExpiresAt > now;

        if (isAlive)
            return;

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
