namespace Rotamo.Keycloak.IntegrationTests.Fixtures;

/// <summary>Shares one Keycloak container between the test classes that read the realm.</summary>
[CollectionDefinition(Name)]
public sealed class KeycloakDefinition : ICollectionFixture<KeycloakFixture>
{
    public const string Name = "Keycloak";
}
