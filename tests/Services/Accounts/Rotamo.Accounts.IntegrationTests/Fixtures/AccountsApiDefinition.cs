namespace Rotamo.Accounts.IntegrationTests.Fixtures;

/// <summary>Shares one API and one SQL Server between the test classes.</summary>
[CollectionDefinition(Name)]
public sealed class AccountsApiDefinition : ICollectionFixture<AccountsApiFactory>
{
    public const string Name = "Accounts API";
}
