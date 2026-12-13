using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Rides.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261213011636_RenameRiderToAccount : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "RiderId",
            schema: "domain",
            table: "Rides",
            newName: "AccountId");

        migrationBuilder.RenameIndex(
            name: "IX_Rides_RiderId_Active",
            schema: "domain",
            table: "Rides",
            newName: "IX_Rides_AccountId_Active");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "AccountId",
            schema: "domain",
            table: "Rides",
            newName: "RiderId");

        migrationBuilder.RenameIndex(
            name: "IX_Rides_AccountId_Active",
            schema: "domain",
            table: "Rides",
            newName: "IX_Rides_RiderId_Active");
    }
}
