using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rotamo.Backoffice.IntegrationTests.Fixtures;

/// <summary>
/// Signs a request in from the <c>X-Test-Roles</c> header (roles separated by commas), so the tests do not need a real
/// Keycloak. A request without the header is anonymous.
/// </summary>
/// <param name="options">The options of the scheme.</param>
/// <param name="logger">The logger factory.</param>
/// <param name="encoder">The URL encoder.</param>
public sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    /// <summary>The name of the scheme.</summary>
    public const string SchemeName = "Test";

    /// <summary>The header that carries the roles of the test user.</summary>
    public const string RolesHeader = "X-Test-Roles";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var hasRoles = Request.Headers.TryGetValue(RolesHeader, out var roles);
        if (!hasRoles)
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new List<Claim>
        {
            new("sub", Guid.CreateVersion7().ToString()),
            new("name", "Test operator"),
            new("rotamo:session_key", "test-session"),
        };
        claims.AddRange(roles.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries).Select(role => new Claim("role", role)));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName, "name", "role"));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
