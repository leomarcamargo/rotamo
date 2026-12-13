using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Accounts.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261213044340_AddDocumentsAndMovePhotoToFiles : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AccountStatusChanges_Accounts_AccountId",
            schema: "domain",
            table: "AccountStatusChanges");

        migrationBuilder.DropColumn(
            name: "DriverLicense_Category",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "DriverLicense_ExpiresOn",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "DriverLicense_Number",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "DriverLicense_VerifiedAt",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "PhotoExtension",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.RenameColumn(
            name: "PhotoVersion",
            schema: "domain",
            table: "Accounts",
            newName: "PhotoFileId");

        migrationBuilder.CreateTable(
            name: "Documents",
            schema: "domain",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Number = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                FileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                SupersededAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Documents", x => x.Id);
                table.ForeignKey(
                    name: "FK_Documents_Accounts_AccountId",
                    column: x => x.AccountId,
                    principalSchema: "domain",
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "DocumentParameters",
            schema: "domain",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Value = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DocumentParameters", x => x.Id);
                table.ForeignKey(
                    name: "FK_DocumentParameters_Documents_DocumentId",
                    column: x => x.DocumentId,
                    principalSchema: "domain",
                    principalTable: "Documents",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "UX_PaymentMethods_AccountId_Token",
            schema: "domain",
            table: "PaymentMethods",
            columns: new[] { "AccountId", "Token" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DocumentParameters_DocumentId_Key",
            schema: "domain",
            table: "DocumentParameters",
            columns: new[] { "DocumentId", "Key" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Documents_AccountId_SubmittedAt",
            schema: "domain",
            table: "Documents",
            columns: new[] { "AccountId", "SubmittedAt" });

        migrationBuilder.CreateIndex(
            name: "UX_Documents_AccountId_Type_Current",
            schema: "domain",
            table: "Documents",
            columns: new[] { "AccountId", "Type" },
            unique: true,
            filter: "[SupersededAt] IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DocumentParameters",
            schema: "domain");

        migrationBuilder.DropTable(
            name: "Documents",
            schema: "domain");

        migrationBuilder.DropIndex(
            name: "UX_PaymentMethods_AccountId_Token",
            schema: "domain",
            table: "PaymentMethods");

        migrationBuilder.RenameColumn(
            name: "PhotoFileId",
            schema: "domain",
            table: "Accounts",
            newName: "PhotoVersion");

        migrationBuilder.AddColumn<string>(
            name: "DriverLicense_Category",
            schema: "domain",
            table: "Accounts",
            type: "nvarchar(2)",
            maxLength: 2,
            nullable: true);

        migrationBuilder.AddColumn<DateOnly>(
            name: "DriverLicense_ExpiresOn",
            schema: "domain",
            table: "Accounts",
            type: "date",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DriverLicense_Number",
            schema: "domain",
            table: "Accounts",
            type: "nvarchar(11)",
            maxLength: 11,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DriverLicense_VerifiedAt",
            schema: "domain",
            table: "Accounts",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PhotoExtension",
            schema: "domain",
            table: "Accounts",
            type: "nvarchar(10)",
            maxLength: 10,
            nullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_AccountStatusChanges_Accounts_AccountId",
            schema: "domain",
            table: "AccountStatusChanges",
            column: "AccountId",
            principalSchema: "domain",
            principalTable: "Accounts",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
