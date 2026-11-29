using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261129130630_AddLeafCapacities : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LeafCapacities",
            columns: table => new
            {
                TeamId = table.Column<int>(type: "INTEGER", nullable: false),
                FeatureWip = table.Column<int>(type: "INTEGER", nullable: false),
                AutomaticallyAdjustFeatureWip = table.Column<bool>(type: "INTEGER", nullable: false),
                UseFixedDatesForThroughput = table.Column<bool>(type: "INTEGER", nullable: false),
                ThroughputHistoryDays = table.Column<int>(type: "INTEGER", nullable: false),
                ThroughputHistoryStartDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                ThroughputHistoryEndDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                ForecastFilterRuleSetJson = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LeafCapacities", x => x.TeamId);
                table.ForeignKey(
                    name: "FK_LeafCapacities_Teams_TeamId",
                    column: x => x.TeamId,
                    principalTable: "Teams",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "LeafCapacities");
    }
}
