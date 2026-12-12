namespace Rotamo.AppHost.Extensions;

/// <summary>Gives a service the settings it needs to read its own secrets from OpenBao.</summary>
internal static class VaultServiceExtensions
{
    /// <summary>
    /// Enables the Vault configuration source of a service. The service receives its role id (not secret) and its
    /// secret id, the only secret delivered outside the vault, and loads <c>secret/rotamo/&lt;service&gt;/keycloak</c>.
    /// The AppRole can read the rest of <c>secret/rotamo/&lt;service&gt;/*</c>, but a secret has to be listed in <c>Vault:Paths</c> to
    /// reach the configuration.
    /// </summary>
    /// <typeparam name="TResource">The resource type.</typeparam>
    /// <param name="resource">The service resource builder.</param>
    /// <param name="openBao">The OpenBao container.</param>
    /// <param name="service">The service name, which is also the AppRole and the secret path.</param>
    /// <param name="secretId">The AppRole secret id parameter of the service.</param>
    /// <returns>The same builder, for chaining.</returns>
    public static IResourceBuilder<TResource> WithVault<TResource>(
        this IResourceBuilder<TResource> resource,
        IResourceBuilder<ContainerResource> openBao,
        string service,
        IResourceBuilder<ParameterResource> secretId)
        where TResource : IResourceWithEnvironment
    {
        return resource
            .WithEnvironment("Vault__Enabled", "true")
            .WithEnvironment("Vault__Address", openBao.GetEndpoint("http"))
            .WithEnvironment("Vault__RoleId", $"rotamo-{service}")
            .WithEnvironment("Vault__SecretId", secretId)
            .WithEnvironment("Vault__Paths__0", $"rotamo/{service}/keycloak");
    }
}
