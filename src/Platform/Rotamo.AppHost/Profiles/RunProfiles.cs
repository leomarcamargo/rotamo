using Microsoft.Extensions.Configuration;
using Rotamo.AppHost.Enums;

namespace Rotamo.AppHost.Profiles;

/// <summary>
/// The dependency map of the services and the run profiles built on it. A new service is added to
/// <see cref="_dependencies"/> and, when it can be worked on alone, gets a profile in <see cref="_definitions"/> and in
/// <c>Properties/launchSettings.json</c>.
/// </summary>
internal static class RunProfiles
{
    /// <summary>The profile that starts everything, used when none is given.</summary>
    public const string All = "all";

    private static readonly Dictionary<string, ServiceDependencies> _dependencies = new()
    {
        ["accounts"] = new ServiceDependencies(
            Resources: [AppHostResource.Keycloak, AppHostResource.OpenBao],
            Calls: ["files"]),
        ["files"] = new ServiceDependencies(
            Resources: [AppHostResource.Storage, AppHostResource.Keycloak, AppHostResource.OpenBao],
            Calls: []),
        ["fleet"] = new ServiceDependencies(
            Resources: [AppHostResource.Redis, AppHostResource.Keycloak, AppHostResource.OpenBao],
            Calls: ["files"]),
        ["rides"] = new ServiceDependencies(
            Resources: [AppHostResource.Redis, AppHostResource.Keycloak, AppHostResource.OpenBao],
            Calls: ["fleet", "accounts"]),
        ["gateway"] = new ServiceDependencies(
            Resources: [AppHostResource.Keycloak],
            Calls: ["accounts", "fleet", "rides"]),
        ["backoffice"] = new ServiceDependencies(
            Resources: [AppHostResource.Keycloak, AppHostResource.OpenBao],
            Calls: ["accounts", "fleet"]),
    };

    private static readonly Dictionary<string, ProfileDefinition> _definitions = new(StringComparer.OrdinalIgnoreCase)
    {
        [All] = new ProfileDefinition(
            Services: [.. _dependencies.Keys],
            AdditionalResources: Enum.GetValues<AppHostResource>()),
        ["accounts"] = new ProfileDefinition(
            Services: ["accounts"],
            AdditionalResources: []),
        ["files"] = new ProfileDefinition(
            Services: ["files"],
            AdditionalResources: []),
        ["fleet"] = new ProfileDefinition(
            Services: ["fleet"],
            AdditionalResources: [AppHostResource.Storage]),
        ["rides"] = new ProfileDefinition(
            Services: ["rides"],
            AdditionalResources: []),
        ["gateway"] = new ProfileDefinition(
            Services: ["gateway"],
            AdditionalResources: []),
        ["backoffice"] = new ProfileDefinition(
            Services: ["backoffice"],
            AdditionalResources: []),
    };

    /// <summary>The names accepted by <c>--profile</c>.</summary>
    public static IReadOnlyCollection<string> Names => _definitions.Keys;

    /// <summary>Resolves the profile chosen with <c>--profile &lt;name&gt;</c> on the command line.</summary>
    /// <param name="args">The command line arguments of the AppHost.</param>
    /// <returns>The resolved profile, or <see cref="All"/> when the argument is absent.</returns>
    /// <exception cref="ArgumentException">The profile is unknown or its name is missing.</exception>
    public static RunProfile FromArguments(string[] args)
    {
        // Only the command line is read, so an unrelated PROFILE environment variable cannot change what starts.
        var name = new ConfigurationBuilder().AddCommandLine(args).Build()["profile"];

        if (name is null && args.Contains("--profile", StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException($"--profile needs a value: {string.Join(", ", Names)}.", nameof(args));

        return Resolve(name ?? All);
    }

    /// <summary>Resolves a profile, following the services each service calls.</summary>
    /// <param name="name">The profile name, in any letter case.</param>
    /// <returns>The resolved profile.</returns>
    /// <exception cref="ArgumentException">The profile is unknown.</exception>
    public static RunProfile Resolve(string name)
    {
        if (!_definitions.TryGetValue(name, out var definition))
        {
            throw new ArgumentException(
                $"Unknown run profile '{name}'. Available profiles: {string.Join(", ", Names)}.",
                nameof(name));
        }

        var services = new List<string>();
        var resources = new HashSet<AppHostResource>(definition.AdditionalResources);

        foreach (var service in definition.Services)
        {
            Add(service, services, resources);
        }

        return new RunProfile(name.ToLowerInvariant(), services, resources);
    }

    private static void Add(
        string service,
        List<string> services,
        HashSet<AppHostResource> resources)
    {
        if (services.Contains(service))
            return;

        var dependencies = _dependencies[service];

        foreach (var called in dependencies.Calls)
        {
            Add(called, services, resources);
        }

        services.Add(service);
        resources.UnionWith(dependencies.Resources);
    }
}
