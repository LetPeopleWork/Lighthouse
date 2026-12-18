using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261218150611_NameReportOwnersByUnit : Migration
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
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "OwnerUnitId",
            table: "Reports",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        // Every report stored before names its owner in the old Team or Portfolio column, each with its own level column.
        migrationBuilder.Sql("""
            UPDATE "Reports"
            SET "OwnerUnitId" = COALESCE("TeamId", "PortfolioId"),
                "OwnerLevelId" = CASE WHEN "TeamId" IS NOT NULL THEN "TeamLevelId" ELSE "PortfolioLevelId" END
            """);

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
