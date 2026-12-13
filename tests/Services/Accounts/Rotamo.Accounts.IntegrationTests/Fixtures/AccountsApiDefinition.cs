namespace Rotamo.Accounts.IntegrationTests.Fixtures;

/// <summary>Shares one API, one SQL Server and one Azurite between the test classes.</summary>
[CollectionDefinition(Name)]
public sealed class AccountsApiDefinition : ICollectionFixture<AccountsApiFactory>
{
    public const string Name = "Accounts API";
}
