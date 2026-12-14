namespace Rotamo.Fleet.IntegrationTests.Fixtures;

/// <summary>
/// Shares one API and one SQL Server between the authorization tests, which only read, so each of their classes does not
/// start a container of its own.
/// </summary>
[CollectionDefinition(Name)]
public sealed class FleetAuthorizationDefinition : ICollectionFixture<FleetApiFactory>
{
    public const string Name = "Fleet authorization API";
}
