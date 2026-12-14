using Rotamo.Backoffice.Authentication.Abstractions;

namespace Rotamo.Backoffice.Authentication.Services;

/// <summary>The <see cref="ICurrentUserSession"/>, registered as scoped so there is one per circuit.</summary>
public sealed class CurrentUserSession : ICurrentUserSession
{
    /// <inheritdoc />
    public string? SessionKey { get; set; }
}
