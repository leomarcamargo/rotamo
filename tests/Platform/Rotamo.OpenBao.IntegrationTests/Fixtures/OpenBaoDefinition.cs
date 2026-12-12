namespace Rotamo.OpenBao.IntegrationTests.Fixtures;

/// <summary>Shares one OpenBao container between the test classes that read the seed.</summary>
[CollectionDefinition(Name)]
public sealed class OpenBaoDefinition : ICollectionFixture<OpenBaoFixture>
{
    public const string Name = "OpenBao";
}
