namespace Rotamo.Rides.IntegrationTests.Fixtures;

/// <summary>
/// Shares one API, one SQL Server and one Redis between the test classes that leave Redis running, so each class does not
/// start its own containers. The class that stops Redis keeps a fixture of its own.
/// </summary>
[CollectionDefinition(Name)]
public sealed class RidesApiDefinition : ICollectionFixture<RidesApiFactory>
{
    public const string Name = "Rides API";
}
