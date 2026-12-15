using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Fleet.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261215144932_AddMessagingAndVersions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "messaging");

        migrationBuilder.AddColumn<long>(
            name: "Version",
            schema: "domain",
            table: "Vehicles",
            type: "bigint",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.AddColumn<long>(
            name: "RideVersion",
            schema: "domain",
            table: "Reservations",
            type: "bigint",
            nullable: false,
            defaultValue: 0L);

        migrationBuilder.CreateTable(
            name: "DeadLetters",
            schema: "messaging",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Queue = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Type = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                CorrelationId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                Traceparent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                AggregateVersion = table.Column<long>(type: "bigint", nullable: true),
                Body = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                Error = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Attempt = table.Column<int>(type: "int", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DeadLetters", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "InboxMessages",
            schema: "messaging",
            columns: table => new
            {
                Consumer = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProcessedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InboxMessages", x => new { x.Consumer, x.MessageId });
            });

        migrationBuilder.CreateTable(
            name: "OutboxMessages",
            schema: "messaging",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Exchange = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Type = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Source = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                CorrelationId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Traceparent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                AggregateVersion = table.Column<long>(type: "bigint", nullable: false),
                Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Attempts = table.Column<int>(type: "int", nullable: false),
                LastError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutboxMessages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DeadLetters_CreatedAt",
            schema: "messaging",
            table: "DeadLetters",
            column: "CreatedAt");

        migrationBuilder.CreateIndex(
            name: "IX_DeadLetters_MessageId",
            schema: "messaging",
            table: "DeadLetters",
            column: "MessageId");

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_Pending",
            schema: "messaging",
            table: "OutboxMessages",
            column: "CreatedAt",
            filter: "[PublishedAt] IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DeadLetters",
            schema: "messaging");

        migrationBuilder.DropTable(
            name: "InboxMessages",
            schema: "messaging");

        migrationBuilder.DropTable(
            name: "OutboxMessages",
            schema: "messaging");

        migrationBuilder.DropColumn(
            name: "Version",
            schema: "domain",
            table: "Vehicles");

        migrationBuilder.DropColumn(
            name: "RideVersion",
            schema: "domain",
            table: "Reservations");
    }
}
