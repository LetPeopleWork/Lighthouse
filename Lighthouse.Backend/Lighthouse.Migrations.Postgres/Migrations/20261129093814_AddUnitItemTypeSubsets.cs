using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261129093814_AddUnitItemTypeSubsets : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<List<string>>(
            name: "ItemTypeSubset",
            table: "Teams",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'");

        migrationBuilder.AddColumn<bool>(
            name: "NeedsItemTypes",
            table: "Teams",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<List<string>>(
            name: "WorkItemTypesAsWritten",
            table: "Teams",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'");

        migrationBuilder.AddColumn<List<string>>(
            name: "ItemTypeSubset",
            table: "Portfolios",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'");

        migrationBuilder.AddColumn<bool>(
            name: "NeedsItemTypes",
            table: "Portfolios",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<List<string>>(
            name: "WorkItemTypesAsWritten",
            table: "Portfolios",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'");

        migrationBuilder.CreateTable(
            name: "UnitTypeLossNotices",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                StoredKind = table.Column<string>(type: "text", nullable: false),
                UnitNumber = table.Column<int>(type: "integer", nullable: false),
                LostType = table.Column<string>(type: "text", nullable: false),
                RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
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
