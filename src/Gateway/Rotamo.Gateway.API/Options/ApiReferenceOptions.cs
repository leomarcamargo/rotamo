using System.ComponentModel.DataAnnotations;

namespace Rotamo.Gateway.API.Options;

/// <summary>Settings of the API reference (Scalar), read from <c>Scalar</c>. It is a tool for development.</summary>
public sealed class ApiReferenceOptions : IValidatableObject
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Scalar";

    /// <summary>Gets or sets whether <c>/scalar</c> and the documents behind it are served.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the client of Keycloak the page signs in with.</summary>
    public string ClientId { get; set; } = "rotamo-scalar";

    /// <summary>Gets or sets the public address of the authorization endpoint of Keycloak, opened by the browser.</summary>
    public string AuthorizationUrl { get; set; } = string.Empty;

    /// <summary>Gets or sets the public address of the token endpoint of Keycloak, called by the browser.</summary>
    public string TokenUrl { get; set; } = string.Empty;

    /// <summary>Gets or sets the address of the gateway as the browser sees it, used in the sign-in redirect.</summary>
    public string PublicUrl { get; set; } = "http://localhost:5000";

    /// <summary>Gets or sets the services that publish a document, by name, with the address of the service.</summary>
    public Dictionary<string, string> Documents { get; set; } = [];

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Enabled)
            yield break;

        if (string.IsNullOrWhiteSpace(AuthorizationUrl))
            yield return new ValidationResult("Scalar:AuthorizationUrl is required when the reference is enabled.", [nameof(AuthorizationUrl)]);

        if (string.IsNullOrWhiteSpace(TokenUrl))
            yield return new ValidationResult("Scalar:TokenUrl is required when the reference is enabled.", [nameof(TokenUrl)]);

        if (string.IsNullOrWhiteSpace(PublicUrl))
            yield return new ValidationResult("Scalar:PublicUrl is required when the reference is enabled.", [nameof(PublicUrl)]);

        if (string.IsNullOrWhiteSpace(ClientId))
            yield return new ValidationResult("Scalar:ClientId is required when the reference is enabled.", [nameof(ClientId)]);
    }
}
