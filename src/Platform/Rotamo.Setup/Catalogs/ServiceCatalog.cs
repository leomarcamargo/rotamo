namespace Rotamo.Setup.Catalogs;

/// <summary>The services that own a database. Each gets one database and one SQL login, named after the service.</summary>
public static class ServiceCatalog
{
    /// <summary>The service names, in lower case. Add a name here when a new service is introduced.</summary>
    public static IReadOnlyList<string> Services { get; } =
        ["accounts", "files", "fleet", "rides", "billing", "payments", "notifications"];

    /// <summary>Gets the database name of a service, such as <c>fleet-db</c>.</summary>
    /// <param name="service">The service name.</param>
    /// <returns>The database name.</returns>
    public static string DatabaseOf(string service) => $"{service}-db";
}
