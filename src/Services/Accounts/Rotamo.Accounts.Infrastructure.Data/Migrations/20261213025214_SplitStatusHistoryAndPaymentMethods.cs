using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Accounts.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261213025214_SplitStatusHistoryAndPaymentMethods : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BlockReason",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "BlockedAt",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "PaymentMethod_AddedAt",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "PaymentMethod_Brand",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "PaymentMethod_LastFour",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "PaymentMethod_Token",
            schema: "domain",
            table: "Accounts");

        migrationBuilder.CreateTable(
            name: "AccountStatusChanges",
            schema: "domain",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                OperatorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AccountStatusChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_AccountStatusChanges_Accounts_AccountId",
                    column: x => x.AccountId,
                    principalSchema: "domain",
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PaymentMethods",
            schema: "domain",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Token = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Brand = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                LastFour = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                IsDefault = table.Column<bool>(type: "bit", nullable: false),
                AddedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PaymentMethods", x => x.Id);
                table.ForeignKey(
                    name: "FK_PaymentMethods_Accounts_AccountId",
                    column: x => x.AccountId,
                    principalSchema: "domain",
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AccountStatusChanges_AccountId_OccurredAt",
            schema: "domain",
            table: "AccountStatusChanges",
            columns: new[] { "AccountId", "OccurredAt" });

        migrationBuilder.CreateIndex(
            name: "IX_PaymentMethods_AccountId_AddedAt",
            schema: "domain",
            table: "PaymentMethods",
            columns: new[] { "AccountId", "AddedAt" });

        migrationBuilder.CreateIndex(
            name: "UX_PaymentMethods_AccountId_Default",
            schema: "domain",
            table: "PaymentMethods",
            column: "AccountId",
            unique: true,
            filter: "[IsDefault] = 1");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AccountStatusChanges",
            schema: "domain");

        migrationBuilder.DropTable(
            name: "PaymentMethods",
            schema: "domain");

        migrationBuilder.AddColumn<string>(
            name: "BlockReason",
            schema: "domain",
            table: "Accounts",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "BlockedAt",
            schema: "domain",
            table: "Accounts",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "PaymentMethod_AddedAt",
            schema: "domain",
            table: "Accounts",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentMethod_Brand",
            schema: "domain",
            table: "Accounts",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentMethod_LastFour",
            schema: "domain",
            table: "Accounts",
            type: "nvarchar(4)",
            maxLength: 4,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PaymentMethod_Token",
            schema: "domain",
            table: "Accounts",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);
    }
}
