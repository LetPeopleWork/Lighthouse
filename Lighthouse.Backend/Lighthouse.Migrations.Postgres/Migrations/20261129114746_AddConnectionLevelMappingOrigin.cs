using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261129114746_AddConnectionLevelMappingOrigin : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ConcurrencyToken",
            table: "ConnectionLevelMappings",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.AddColumn<string>(
            name: "Origin",
            table: "ConnectionLevelMappings",
            type: "text",
            nullable: false,
            defaultValue: "FilledFromUnits");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ConcurrencyToken",
            table: "ConnectionLevelMappings");

        migrationBuilder.DropColumn(
            name: "Origin",
            table: "ConnectionLevelMappings");
    }
}
