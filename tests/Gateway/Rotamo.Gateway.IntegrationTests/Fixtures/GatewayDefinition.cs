namespace Rotamo.Gateway.IntegrationTests.Fixtures;

/// <summary>Shares one gateway between the test classes.</summary>
[CollectionDefinition(Name)]
public sealed class GatewayDefinition : ICollectionFixture<GatewayFactory>
{
    public const string Name = "Gateway";
}
