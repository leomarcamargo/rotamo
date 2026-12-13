namespace Rotamo.AppHost.Extensions;

/// <summary>Gives an API the settings it needs to validate tokens and to get its own tokens from Keycloak.</summary>
internal static class AuthenticationServiceExtensions
{
    /// <summary>The public address of Keycloak. It is the <c>KC_HOSTNAME</c>, so it is also the host of every issuer.</summary>
    public const string KeycloakPublicUrl = "http://localhost:18080";

    // Keycloak puts this issuer in every token, whatever address the caller used to reach it.
    private const string PublicIssuer = KeycloakPublicUrl + "/realms/rotamo";

    /// <summary>
    /// Points the service at Keycloak by its internal address: the discovery document that validates tokens and the
    /// token endpoint of the client credentials flow. The issuer stays the public one. The client id and the secret of
    /// the service come from OpenBao (<see cref="VaultServiceExtensions"/>).
    /// </summary>
    /// <typeparam name="TResource">The resource type.</typeparam>
    /// <param name="resource">The service resource builder.</param>
    /// <param name="keycloak">The Keycloak container.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IResourceBuilder<TResource> WithAuthentication<TResource>(
        this IResourceBuilder<TResource> resource,
        IResourceBuilder<ContainerResource> keycloak)
        where TResource : IResourceWithEnvironment, IResourceWithWaitSupport
    {
        var endpoint = keycloak.GetEndpoint("http");

        return resource
            .WithEnvironment("Authentication__ValidIssuer", PublicIssuer)

            // The local Keycloak serves plain HTTP, in Compose too, where the service runs as Production.
            .WithEnvironment("Authentication__RequireHttpsMetadata", "false")
            .WithEnvironment(
                "Authentication__MetadataAddress",
                ReferenceExpression.Create($"{endpoint}/realms/rotamo/.well-known/openid-configuration"))
            .WithEnvironment(
                "Keycloak__TokenEndpoint",
                ReferenceExpression.Create($"{endpoint}/realms/rotamo/protocol/openid-connect/token"))
            .WaitFor(keycloak);
    }
}
