namespace Rotamo.Files.IntegrationTests.Fixtures;

/// <summary>Shares one API, one SQL Server and one Azurite between the test classes.</summary>
[CollectionDefinition(Name)]
public sealed class FilesApiDefinition : ICollectionFixture<FilesApiFactory>
{
    public const string Name = "Files API";
}
