using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261129130640_AddLeafCapacities : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "LeafCapacities",
            columns: table => new
            {
                TeamId = table.Column<int>(type: "integer", nullable: false),
                FeatureWip = table.Column<int>(type: "integer", nullable: false),
                AutomaticallyAdjustFeatureWip = table.Column<bool>(type: "boolean", nullable: false),
                UseFixedDatesForThroughput = table.Column<bool>(type: "boolean", nullable: false),
                ThroughputHistoryDays = table.Column<int>(type: "integer", nullable: false),
                ThroughputHistoryStartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ThroughputHistoryEndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ForecastFilterRuleSetJson = table.Column<string>(type: "text", nullable: true)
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
