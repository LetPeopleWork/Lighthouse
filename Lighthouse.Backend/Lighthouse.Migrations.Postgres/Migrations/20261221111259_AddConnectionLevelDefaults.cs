using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261221111259_AddConnectionLevelDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ConnectionLevelDefaults",
            columns: table => new
            {
                LevelKey = table.Column<int>(type: "integer", nullable: false),
                ConnectionId = table.Column<int>(type: "integer", nullable: false),
                ParentSources = table.Column<string>(type: "text", nullable: true),
                EstimationFieldId = table.Column<int>(type: "integer", nullable: true),
                EstimationUnit = table.Column<string>(type: "text", nullable: true),
                UseNonNumericEstimation = table.Column<bool>(type: "boolean", nullable: false),
                EstimationCategoryValues = table.Column<List<string>>(type: "text[]", nullable: false),
                DependencyFieldId = table.Column<int>(type: "integer", nullable: true),
                SizeEstimateFieldId = table.Column<int>(type: "integer", nullable: true),
                FeatureOwnerFieldId = table.Column<int>(type: "integer", nullable: true),
                ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ConnectionLevelDefaults", x => new { x.ConnectionId, x.LevelKey });
                table.ForeignKey(
                    name: "FK_ConnectionLevelDefaults_WorkTrackingSystemConnections_Conne~",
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
