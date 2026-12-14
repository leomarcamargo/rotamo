using System.ComponentModel.DataAnnotations;

namespace Rotamo.Infrastructure.CrossCutting.Security.Options;

/// <summary>Settings of the JWT validation, read from the <c>Authentication</c> section.</summary>
public sealed class JwtAuthenticationOptions : IValidatableObject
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
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the audiences a token may carry, for a host that fronts several APIs, such as the gateway. A token is
    /// accepted when it carries at least one of them. Used together with, or instead of, <see cref="Audience"/>.
    /// </summary>
    public string[] Audiences { get; set; } = [];

    /// <summary>Gets every audience the host accepts: <see cref="Audience"/> and <see cref="Audiences"/>.</summary>
    public IReadOnlyList<string> AcceptedAudiences => [.. Audiences, .. string.IsNullOrWhiteSpace(Audience) ? [] : new[] { Audience }];

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AcceptedAudiences.Count == 0)
            yield return new ValidationResult("Set Authentication:Audience or Authentication:Audiences.", [nameof(Audience)]);
    }
}
