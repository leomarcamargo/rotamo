using System.ComponentModel.DataAnnotations;

namespace Rotamo.Infrastructure.CrossCutting.Security.Options;

/// <summary>Settings of the JWT validation, read from the <c>Authentication</c> section.</summary>
public sealed class JwtAuthenticationOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Authentication";

    /// <summary>Gets or sets the internal OpenID discovery address, reached by the service itself.</summary>
    [Required]
    public string MetadataAddress { get; set; } = string.Empty;

    /// <summary>Gets or sets the public issuer the tokens carry, which can differ from the internal address.</summary>
    [Required]
    public string ValidIssuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether the metadata address must use HTTPS. It is true by default and is always off in Development.
    /// Compose and the AppHost turn it off because the local Keycloak serves plain HTTP.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>Gets or sets the audience of this API. A token issued for another API is refused.</summary>
    [Required]
    public string Audience { get; set; } = string.Empty;
}
