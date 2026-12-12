using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Backend.Migrations;

/// <inheritdoc />
public partial class _20261212062102_AddLevelIdToUnitRows : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WithinSleSnapshots_OwnerId_OwnerType_Horizon_RecordedAt",
            table: "WithinSleSnapshots");

        migrationBuilder.DropIndex(
            name: "IX_ProcessBehaviorSnapshots_OwnerId_OwnerType_MetricType_RecordedAt",
            table: "ProcessBehaviorSnapshots");

        migrationBuilder.DropIndex(
            name: "IX_PercentilesOverTimeSnapshots_OwnerId_OwnerType_MetricType_Horizon_RecordedAt",
            table: "PercentilesOverTimeSnapshots");

        migrationBuilder.DropIndex(
            name: "IX_BlockedCountSnapshots_OwnerId_OwnerType_RecordedAt",
            table: "BlockedCountSnapshots");

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "WithinSleSnapshots",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "UserPermissions",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "UnitTypeLossNotices",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "RefreshLogs",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "RbacGroupMappings",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "ProcessBehaviorSnapshots",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "PercentilesOverTimeSnapshots",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "BlockedCountSnapshots",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<int>(
            name: "LevelId",
            table: "ApiKeyPermissions",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.Sql("""UPDATE "BlockedCountSnapshots" SET "LevelId" = CASE "OwnerType" WHEN 0 THEN 1 WHEN 1 THEN 2 ELSE 0 END""");
        migrationBuilder.Sql("""UPDATE "PercentilesOverTimeSnapshots" SET "LevelId" = CASE "OwnerType" WHEN 0 THEN 1 WHEN 1 THEN 2 ELSE 0 END""");
        migrationBuilder.Sql("""UPDATE "ProcessBehaviorSnapshots" SET "LevelId" = CASE "OwnerType" WHEN 0 THEN 1 WHEN 1 THEN 2 ELSE 0 END""");
        migrationBuilder.Sql("""UPDATE "WithinSleSnapshots" SET "LevelId" = CASE "OwnerType" WHEN 0 THEN 1 WHEN 1 THEN 2 ELSE 0 END""");
        migrationBuilder.Sql("""UPDATE "UserPermissions" SET "LevelId" = CASE "ScopeType" WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE NULL END""");
        migrationBuilder.Sql("""UPDATE "RbacGroupMappings" SET "LevelId" = CASE "ScopeType" WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE NULL END""");
        migrationBuilder.Sql("""UPDATE "ApiKeyPermissions" SET "LevelId" = CASE "ScopeType" WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE NULL END""");
        migrationBuilder.Sql("""UPDATE "RefreshLogs" SET "LevelId" = CASE "Type" WHEN 0 THEN 1 ELSE 2 END""");
        migrationBuilder.Sql("""UPDATE "UnitTypeLossNotices" SET "LevelId" = CASE "StoredKind" WHEN 'Team' THEN 1 WHEN 'Portfolio' THEN 2 ELSE NULL END""");

        migrationBuilder.CreateIndex(
            name: "IX_WithinSleSnapshots_OwnerId_OwnerType_LevelId_Horizon_RecordedAt",
            table: "WithinSleSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "LevelId", "Horizon", "RecordedAt" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProcessBehaviorSnapshots_OwnerId_OwnerType_LevelId_MetricType_RecordedAt",
            table: "ProcessBehaviorSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "LevelId", "MetricType", "RecordedAt" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PercentilesOverTimeSnapshots_OwnerId_OwnerType_LevelId_MetricType_Horizon_RecordedAt",
            table: "PercentilesOverTimeSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "LevelId", "MetricType", "Horizon", "RecordedAt" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_BlockedCountSnapshots_OwnerId_OwnerType_LevelId_RecordedAt",
            table: "BlockedCountSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "LevelId", "RecordedAt" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WithinSleSnapshots_OwnerId_OwnerType_LevelId_Horizon_RecordedAt",
            table: "WithinSleSnapshots");

        migrationBuilder.DropIndex(
            name: "IX_ProcessBehaviorSnapshots_OwnerId_OwnerType_LevelId_MetricType_RecordedAt",
            table: "ProcessBehaviorSnapshots");

        migrationBuilder.DropIndex(
            name: "IX_PercentilesOverTimeSnapshots_OwnerId_OwnerType_LevelId_MetricType_Horizon_RecordedAt",
            table: "PercentilesOverTimeSnapshots");

        migrationBuilder.DropIndex(
            name: "IX_BlockedCountSnapshots_OwnerId_OwnerType_LevelId_RecordedAt",
            table: "BlockedCountSnapshots");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "WithinSleSnapshots");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "UserPermissions");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "UnitTypeLossNotices");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "RefreshLogs");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "RbacGroupMappings");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "ProcessBehaviorSnapshots");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "PercentilesOverTimeSnapshots");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "BlockedCountSnapshots");

        migrationBuilder.DropColumn(
            name: "LevelId",
            table: "ApiKeyPermissions");

        migrationBuilder.CreateIndex(
            name: "IX_WithinSleSnapshots_OwnerId_OwnerType_Horizon_RecordedAt",
            table: "WithinSleSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "Horizon", "RecordedAt" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ProcessBehaviorSnapshots_OwnerId_OwnerType_MetricType_RecordedAt",
            table: "ProcessBehaviorSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "MetricType", "RecordedAt" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PercentilesOverTimeSnapshots_OwnerId_OwnerType_MetricType_Horizon_RecordedAt",
            table: "PercentilesOverTimeSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "MetricType", "Horizon", "RecordedAt" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_BlockedCountSnapshots_OwnerId_OwnerType_RecordedAt",
            table: "BlockedCountSnapshots",
            columns: new[] { "OwnerId", "OwnerType", "RecordedAt" },
            unique: true);
    }
}
