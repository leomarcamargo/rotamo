using System.ComponentModel.DataAnnotations;

namespace Rotamo.Backoffice.Authentication.Options;

/// <summary>
/// The identity of the back office as a client of Keycloak, read from the <c>Keycloak</c> section. The client id and
/// the secret come from OpenBao (<c>secret/rotamo/backoffice/keycloak</c>).
/// </summary>
public sealed class OidcClientOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Keycloak";

    /// <summary>Gets or sets the token endpoint, reached by the back office itself to renew the access token.</summary>
    [Required]
    public string TokenEndpoint { get; set; } = string.Empty;

    /// <summary>Gets or sets the client id.</summary>
    [Required]
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Gets or sets the client secret.</summary>
    [Required]
    public string ClientSecret { get; set; } = string.Empty;
}
