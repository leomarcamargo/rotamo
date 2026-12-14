namespace Rotamo.Fleet.IntegrationTests.Fixtures;

/// <summary>
/// Shares one API and one SQL Server between the test classes that do not move the clock, so each class does not start its
/// own container. The reservation tests advance the clock and keep a fixture of their own.
/// </summary>
[CollectionDefinition(Name)]
public sealed class FleetApiDefinition : ICollectionFixture<FleetApiFactory>
{
    public const string Name = "Fleet API";
}
