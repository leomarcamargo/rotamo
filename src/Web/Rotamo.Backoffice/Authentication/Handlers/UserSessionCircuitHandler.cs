using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Constants;

namespace Rotamo.Backoffice.Authentication.Handlers;

/// <summary>
/// Ties each circuit to the session of the operator who opened it. The key is read once, when the circuit opens, and
/// kept in the scoped <see cref="ICurrentUserSession"/>, which the typed clients of the circuit put on their requests.
/// </summary>
/// <param name="authenticationStateProvider">Gives the principal that opened the circuit.</param>
/// <param name="currentUserSession">The session of this circuit.</param>
public sealed class UserSessionCircuitHandler(
    AuthenticationStateProvider authenticationStateProvider,
    ICurrentUserSession currentUserSession) : CircuitHandler
{
    /// <inheritdoc />
    public override async Task OnCircuitOpenedAsync(
        Circuit circuit,
        CancellationToken cancellationToken)
    {
        // The operator of a circuit cannot change: the sign-in happens outside it, so there is no state change to follow.
#pragma warning disable BL0013
        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
#pragma warning restore BL0013
        currentUserSession.SessionKey = state.User.FindFirst(SessionClaimTypes.SessionKey)?.Value;
    }
}
