using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261218150602_NameReportOwnersByUnit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_Reports_PortfolioLevelId",
            table: "Reports");

        migrationBuilder.AddColumn<int>(
            name: "OwnerLevelId",
            table: "Reports",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "OwnerUnitId",
            table: "Reports",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateIndex(
            name: "IX_Reports_OwnerLevelId_OwnerUnitId",
            table: "Reports",
            columns: new[] { "OwnerLevelId", "OwnerUnitId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_Reports_PortfolioLevelId",
            table: "Reports",
            sql: "\"PortfolioLevelId\" <> 1");

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Units_OwnerLevelId_OwnerUnitId",
            table: "Reports",
            columns: new[] { "OwnerLevelId", "OwnerUnitId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        // SQLite adds the foreign key by rebuilding the table, so the owners are filled after it. Every report stored before names its owner in the old Team or Portfolio column, each with its own level column.
        migrationBuilder.Sql("""
            UPDATE "Reports"
            SET "OwnerUnitId" = COALESCE("TeamId", "PortfolioId"),
                "OwnerLevelId" = CASE WHEN "TeamId" IS NOT NULL THEN "TeamLevelId" ELSE "PortfolioLevelId" END
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Units_OwnerLevelId_OwnerUnitId",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_Reports_OwnerLevelId_OwnerUnitId",
            table: "Reports");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Reports_PortfolioLevelId",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "OwnerLevelId",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "OwnerUnitId",
            table: "Reports");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Reports_PortfolioLevelId",
            table: "Reports",
            sql: "\"PortfolioLevelId\" = 2");
    }
}
