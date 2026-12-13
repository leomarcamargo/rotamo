using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Accounts.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261213013252_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "domain");

        migrationBuilder.CreateTable(
            name: "Accounts",
            schema: "domain",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                BlockedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                BlockReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                DriverLicense_Number = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                DriverLicense_Category = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                DriverLicense_ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                DriverLicense_VerifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                PaymentMethod_Token = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                PaymentMethod_Brand = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                PaymentMethod_LastFour = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                PaymentMethod_AddedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                PhotoVersion = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                PhotoExtension = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Accounts", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Accounts_Email",
            schema: "domain",
            table: "Accounts",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Accounts_Status_CreatedAt",
            schema: "domain",
            table: "Accounts",
            columns: new[] { "Status", "CreatedAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Accounts",
            schema: "domain");
    }
}
