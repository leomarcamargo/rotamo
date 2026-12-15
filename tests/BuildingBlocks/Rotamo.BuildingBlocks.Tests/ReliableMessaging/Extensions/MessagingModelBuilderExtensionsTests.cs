using Microsoft.Data.SqlClient;
using Rotamo.BuildingBlocks.Tests.ReliableMessaging.Fixtures;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.ReliableMessaging.Extensions;

public sealed class MessagingModelBuilderExtensionsTests(ReliableMessagingSqlFixture sqlFixture) : IClassFixture<ReliableMessagingSqlFixture>
{
    [Fact]
    public async Task ApplyMessaging_ShouldCreateTheTablesInTheMessagingSchemaWhateverTheDefaultSchemaIs()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        // The context of the test has "domain" as its default schema, like the context of a service.
        var connectionString = await sqlFixture.CreateDatabaseAsync(cancellationToken);

        var tables = await ReadTablesAsync(connectionString, cancellationToken);

        tables.ShouldContain("messaging.OutboxMessages");
        tables.ShouldContain("messaging.InboxMessages");
        tables.ShouldContain("messaging.DeadLetters");
        tables.ShouldContain("domain.Effects");
        tables.ShouldNotContain("domain.OutboxMessages");
    }

    private static async Task<List<string>> ReadTablesAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT TABLE_SCHEMA + '.' + TABLE_NAME FROM INFORMATION_SCHEMA.TABLES", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var tables = new List<string>();

        while (await reader.ReadAsync(cancellationToken))
            tables.Add(reader.GetString(0));

        return tables;
    }
}
