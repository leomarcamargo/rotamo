using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Files.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261213033611_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "domain");

        migrationBuilder.CreateTable(
            name: "Files",
            schema: "domain",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Folder = table.Column<string>(type: "nvarchar(63)", maxLength: 63, nullable: false),
                BlobName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                OriginalName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Size = table.Column<long>(type: "bigint", nullable: false),
                Sha256 = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UploadedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ConfirmedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Files", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Files_ExpiresAt_Pending",
            schema: "domain",
            table: "Files",
            column: "ExpiresAt",
            filter: "[ExpiresAt] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Files_Folder_BlobName",
            schema: "domain",
            table: "Files",
            columns: new[] { "Folder", "BlobName" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Files_OwnerId_Folder",
            schema: "domain",
            table: "Files",
            columns: new[] { "OwnerId", "Folder" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Files",
            schema: "domain");
    }
}
