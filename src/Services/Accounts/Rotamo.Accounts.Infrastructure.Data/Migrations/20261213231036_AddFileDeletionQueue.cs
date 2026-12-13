using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Accounts.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261213231036_AddFileDeletionQueue : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "FileDeletions",
            schema: "domain",
            columns: table => new
            {
                FileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_FileDeletions", x => x.FileId);
            });

        migrationBuilder.CreateIndex(
            name: "IX_FileDeletions_RequestedAt",
            schema: "domain",
            table: "FileDeletions",
            column: "RequestedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "FileDeletions",
            schema: "domain");
    }
}
