using System.Security.Claims;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;

namespace Rotamo.Infrastructure.CrossCutting.Security.Extensions;

/// <summary>Reads the identity of the caller from the access token.</summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>Gets the token subject as a Guid.</summary>
    /// <param name="user">The caller.</param>
    /// <returns>The subject, or <see cref="Guid.Empty"/> when the token has none or it is not a Guid.</returns>
    public static Guid GetSubjectId(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var subject = user.FindFirst(SecurityClaimTypes.Subject)?.Value;
        return Guid.TryParse(subject, out var subjectId) ? subjectId : Guid.Empty;
    }

    /// <summary>Gets the display name of the caller from the <c>name</c> claim.</summary>
    /// <param name="user">The caller.</param>
    /// <returns>The name, or an empty text when the token has none.</returns>
    public static string GetName(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.FindFirst(SecurityClaimTypes.Name)?.Value ?? string.Empty;
    }

    /// <summary>Gets the e-mail address of the caller from the <c>email</c> claim.</summary>
    /// <param name="user">The caller.</param>
    /// <returns>The e-mail, or an empty text when the token has none.</returns>
    public static string GetEmail(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);

        return user.FindFirst(SecurityClaimTypes.Email)?.Value ?? string.Empty;
    }
}
