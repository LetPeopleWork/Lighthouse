using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261129093805_AddUnitItemTypeSubsets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ItemTypeSubset",
            table: "Teams",
            type: "TEXT",
            nullable: false,
            defaultValue: "[]");

        migrationBuilder.AddColumn<bool>(
            name: "NeedsItemTypes",
            table: "Teams",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "WorkItemTypesAsWritten",
            table: "Teams",
            type: "TEXT",
            nullable: false,
            defaultValue: "[]");

        migrationBuilder.AddColumn<string>(
            name: "ItemTypeSubset",
            table: "Portfolios",
            type: "TEXT",
            nullable: false,
            defaultValue: "[]");

        migrationBuilder.AddColumn<bool>(
            name: "NeedsItemTypes",
            table: "Portfolios",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "WorkItemTypesAsWritten",
            table: "Portfolios",
            type: "TEXT",
            nullable: false,
            defaultValue: "[]");

        migrationBuilder.CreateTable(
            name: "UnitTypeLossNotices",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                StoredKind = table.Column<string>(type: "TEXT", nullable: false),
                UnitNumber = table.Column<int>(type: "INTEGER", nullable: false),
                LostType = table.Column<string>(type: "TEXT", nullable: false),
                RecordedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UnitTypeLossNotices", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "UnitTypeLossNotices");

        migrationBuilder.DropColumn(
            name: "ItemTypeSubset",
            table: "Teams");

        migrationBuilder.DropColumn(
            name: "NeedsItemTypes",
            table: "Teams");

        migrationBuilder.DropColumn(
            name: "WorkItemTypesAsWritten",
            table: "Teams");

        migrationBuilder.DropColumn(
            name: "ItemTypeSubset",
            table: "Portfolios");

        migrationBuilder.DropColumn(
            name: "NeedsItemTypes",
            table: "Portfolios");

        migrationBuilder.DropColumn(
            name: "WorkItemTypesAsWritten",
            table: "Portfolios");
    }
}
