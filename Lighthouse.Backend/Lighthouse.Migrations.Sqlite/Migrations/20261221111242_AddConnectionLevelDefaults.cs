using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261221111242_AddConnectionLevelDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ConnectionLevelDefaults",
            columns: table => new
            {
                LevelKey = table.Column<int>(type: "INTEGER", nullable: false),
                ConnectionId = table.Column<int>(type: "INTEGER", nullable: false),
                ParentSources = table.Column<string>(type: "TEXT", nullable: true),
                EstimationFieldId = table.Column<int>(type: "INTEGER", nullable: true),
                EstimationUnit = table.Column<string>(type: "TEXT", nullable: true),
                UseNonNumericEstimation = table.Column<bool>(type: "INTEGER", nullable: false),
                EstimationCategoryValues = table.Column<string>(type: "TEXT", nullable: false),
                DependencyFieldId = table.Column<int>(type: "INTEGER", nullable: true),
                SizeEstimateFieldId = table.Column<int>(type: "INTEGER", nullable: true),
                FeatureOwnerFieldId = table.Column<int>(type: "INTEGER", nullable: true),
                ConcurrencyToken = table.Column<Guid>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConnectionLevelDefaults", x => new { x.ConnectionId, x.LevelKey });
                table.ForeignKey(
                    name: "FK_ConnectionLevelDefaults_WorkTrackingSystemConnections_ConnectionId",
                    column: x => x.ConnectionId,
                    principalTable: "WorkTrackingSystemConnections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ConnectionLevelDefaults");
    }
}
