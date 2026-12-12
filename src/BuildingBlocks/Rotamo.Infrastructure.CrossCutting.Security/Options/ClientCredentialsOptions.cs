using System.ComponentModel.DataAnnotations;

namespace Rotamo.Infrastructure.CrossCutting.Security.Options;

/// <summary>
/// Settings of the client credentials flow, read from the <c>Keycloak</c> section. The client id and the secret come
/// from OpenBao (<c>secret/rotamo/&lt;service&gt;/keycloak</c>).
/// </summary>
public sealed class ClientCredentialsOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Keycloak";

    /// <summary>Gets or sets the token endpoint, reached by the service itself.</summary>
    [Required]
    public string TokenEndpoint { get; set; } = string.Empty;

    /// <summary>Gets or sets the client id of the service.</summary>
    [Required]
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Gets or sets the client secret of the service.</summary>
    [Required]
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Gets or sets how long before its expiry a cached token is replaced.</summary>
    public TimeSpan RefreshSkew { get; set; } = TimeSpan.FromSeconds(30);
}
