using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Rotamo.Backoffice.UnitTests.Fakes;

/// <summary>Gives the principal that opened the circuit.</summary>
/// <param name="principal">The principal.</param>
public sealed class FakeAuthenticationStateProvider(ClaimsPrincipal principal) : AuthenticationStateProvider
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        Task.FromResult(new AuthenticationState(principal));
}
