using System.ComponentModel.DataAnnotations;

namespace Rotamo.Backoffice.Authentication.Options;

/// <summary>Where the back office finds the identity provider, read from the <c>Authentication</c> section.</summary>
public sealed class BackofficeAuthenticationOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Authentication";

    /// <summary>Gets or sets the OpenID Connect discovery document, reached by the back office itself.</summary>
    [Required]
    public string MetadataAddress { get; set; } = string.Empty;

    /// <summary>Gets or sets whether the discovery document must be served over HTTPS. Off only for the local Keycloak.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>Gets or sets how long the sign-in cookie lasts.</summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(8);

    /// <summary>Gets or sets how long before its expiry an access token is replaced.</summary>
    public TimeSpan RefreshSkew { get; set; } = TimeSpan.FromSeconds(30);
}
