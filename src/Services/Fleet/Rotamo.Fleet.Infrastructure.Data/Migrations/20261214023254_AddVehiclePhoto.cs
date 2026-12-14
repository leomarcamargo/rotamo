using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Rotamo.Fleet.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261214023254_AddVehiclePhoto : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "PhotoFileId",
            schema: "domain",
            table: "Vehicles",
            type: "uniqueidentifier",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PhotoFileId",
            schema: "domain",
            table: "Vehicles");
    }
}
