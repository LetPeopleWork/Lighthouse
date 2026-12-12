using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Lighthouse.Migrations.Postgres.Migrations;

/// <inheritdoc />
public partial class _20261212105220_MoveUnitsIntoOneTable : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // A level is named by its number: the Team level is 1 and the level above it 2.
        migrationBuilder.Sql(@"UPDATE ""Levels"" SET ""Key"" = CASE ""Key"" WHEN 'Team' THEN '1' WHEN 'Portfolio' THEN '2' ELSE ""Key"" END;
UPDATE ""ConnectionLevelMappings"" SET ""LevelKey"" = CASE ""LevelKey"" WHEN 'Team' THEN '1' WHEN 'Portfolio' THEN '2' ELSE ""LevelKey"" END;
ALTER TABLE ""Levels"" ALTER COLUMN ""Key"" TYPE integer USING ""Key""::integer;
ALTER TABLE ""ConnectionLevelMappings"" ALTER COLUMN ""LevelKey"" TYPE integer USING ""LevelKey""::integer;");

        // Teams and Portfolios stay as they are; their rows are copied into the one units table, each keeping its number.
        migrationBuilder.Sql(@"CREATE TABLE ""Units"" (
    ""LevelId"" integer NOT NULL,
    ""Id"" integer NOT NULL,
    ""ConcurrencyToken"" uuid NOT NULL,
    ""Name"" text NOT NULL,
    ""DataRetrievalValue"" text NOT NULL,
    ""UpdateTime"" timestamp with time zone NOT NULL,
    ""WorkItemTypes"" text[] NOT NULL,
    ""ItemTypeSubset"" text[] NOT NULL,
    ""NeedsItemTypes"" boolean NOT NULL,
    ""WorkItemTypesAsWritten"" text[] NOT NULL,
    ""ToDoStates"" text[] NOT NULL,
    ""DoingStates"" text[] NOT NULL,
    ""DoneStates"" text[] NOT NULL,
    ""ServiceLevelExpectationProbability"" integer NOT NULL,
    ""ServiceLevelExpectationRange"" integer NOT NULL,
    ""SystemWIPLimit"" integer NOT NULL,
    ""WorkTrackingSystemConnectionId"" integer NOT NULL,
    ""WaitStates"" text[] NOT NULL,
    ""BlockedRuleSetJson"" text,
    ""StateMappings"" text NOT NULL,
    ""CycleTimeDefinitions"" text NOT NULL,
    ""DoneItemsCutoffDays"" integer NOT NULL,
    ""StalenessThresholdDays"" integer NOT NULL,
    ""BlockedStalenessThresholdDays"" integer NOT NULL,
    ""ProcessBehaviourChartBaselineStartDate"" timestamp with time zone,
    ""ProcessBehaviourChartBaselineEndDate"" timestamp with time zone,
    ""EstimationAdditionalFieldDefinitionId"" integer,
    ""EstimationUnit"" text,
    ""UseNonNumericEstimation"" boolean NOT NULL,
    ""EstimationCategoryValues"" text[] NOT NULL,
    ""ParentOverrideAdditionalFieldDefinitionId"" integer,
    ""ParentSources"" text,
    ""Kind"" character varying(13) NOT NULL,
    ""EstimationSource"" integer NOT NULL,
    ""ParentOverrideSource"" integer NOT NULL,
    ""DefaultAmountOfWorkItemsPerFeature"" integer,
    ""InfersDefaultFeatureSize"" boolean DEFAULT TRUE,
    ""OwningTeamId"" integer,
    ""OwningTeamLevelId"" integer DEFAULT 1,
    ""FeatureOwnerAdditionalFieldDefinitionId"" integer,
    ""SizeEstimateAdditionalFieldDefinitionId"" integer,
    ""DependencyOverrideAdditionalFieldDefinitionId"" integer,
    ""IgnoreDependencies"" boolean,
    ""UsePercentileToCalculateDefaultAmountOfWorkItems"" boolean,
    ""PercentileHistoryInDays"" integer,
    ""DefaultWorkItemPercentile"" integer,
    ""OverrideRealChildCountStates"" text[],
    ""ForecastInputFingerprint"" text,
    ""DependencyFieldSource"" integer,
    ""FeatureOwnerFieldSource"" integer,
    ""SizeEstimateFieldSource"" integer,
    ""FeatureWIP"" integer,
    ""AutomaticallyAdjustFeatureWIP"" boolean,
    ""UseFixedDatesForThroughput"" boolean,
    ""ThroughputHistoryStartDate"" timestamp with time zone,
    ""ThroughputHistoryEndDate"" timestamp with time zone,
    ""ThroughputHistory"" integer,
    ""ForecastFilterRuleSetJson"" text,
    CONSTRAINT ""PK_Units"" PRIMARY KEY (""LevelId"", ""Id""),
    CONSTRAINT ""CK_Units_KindIsTeamExactlyOnLevel1"" CHECK ((""Kind"" = 'Team') = (""LevelId"" = 1)),
    CONSTRAINT ""CK_Units_OwningTeamLevelId"" CHECK (""OwningTeamLevelId"" IS NULL OR ""OwningTeamLevelId"" = 1),
    CONSTRAINT ""FK_Units_Units_OwningTeamLevelId_OwningTeamId"" FOREIGN KEY (""OwningTeamLevelId"", ""OwningTeamId"") REFERENCES ""Units"" (""LevelId"", ""Id"") ON DELETE SET NULL,
    CONSTRAINT ""FK_Units_WorkTrackingSystemConnections_WorkTrackingSystemConne~"" FOREIGN KEY (""WorkTrackingSystemConnectionId"") REFERENCES ""WorkTrackingSystemConnections"" (""Id"") ON DELETE CASCADE
);

CREATE INDEX ""IX_Units_OwningTeamLevelId_OwningTeamId"" ON ""Units"" (""OwningTeamLevelId"", ""OwningTeamId"");
CREATE INDEX ""IX_Units_WorkTrackingSystemConnectionId"" ON ""Units"" (""WorkTrackingSystemConnectionId"");");

        migrationBuilder.Sql(@"INSERT INTO ""Units"" (""LevelId"", ""Kind"", ""Id"", ""ConcurrencyToken"", ""Name"", ""DataRetrievalValue"", ""UpdateTime"", ""WorkItemTypes"", ""ItemTypeSubset"", ""NeedsItemTypes"", ""WorkItemTypesAsWritten"", ""ToDoStates"", ""DoingStates"", ""DoneStates"", ""ServiceLevelExpectationProbability"", ""ServiceLevelExpectationRange"", ""SystemWIPLimit"", ""WorkTrackingSystemConnectionId"", ""WaitStates"", ""BlockedRuleSetJson"", ""StateMappings"", ""CycleTimeDefinitions"", ""DoneItemsCutoffDays"", ""StalenessThresholdDays"", ""BlockedStalenessThresholdDays"", ""ProcessBehaviourChartBaselineStartDate"", ""ProcessBehaviourChartBaselineEndDate"", ""EstimationAdditionalFieldDefinitionId"", ""EstimationUnit"", ""UseNonNumericEstimation"", ""EstimationCategoryValues"", ""ParentOverrideAdditionalFieldDefinitionId"", ""ParentSources"", ""EstimationSource"", ""ParentOverrideSource"", ""InfersDefaultFeatureSize"", ""OwningTeamLevelId"", ""FeatureWIP"", ""AutomaticallyAdjustFeatureWIP"", ""UseFixedDatesForThroughput"", ""ThroughputHistoryStartDate"", ""ThroughputHistoryEndDate"", ""ThroughputHistory"", ""ForecastFilterRuleSetJson"")
SELECT 1, 'Team', ""Id"", ""ConcurrencyToken"", ""Name"", ""DataRetrievalValue"", ""UpdateTime"", ""WorkItemTypes"", ""ItemTypeSubset"", ""NeedsItemTypes"", ""WorkItemTypesAsWritten"", ""ToDoStates"", ""DoingStates"", ""DoneStates"", ""ServiceLevelExpectationProbability"", ""ServiceLevelExpectationRange"", ""SystemWIPLimit"", ""WorkTrackingSystemConnectionId"", ""WaitStates"", ""BlockedRuleSetJson"", ""StateMappings"", ""CycleTimeDefinitions"", ""DoneItemsCutoffDays"", ""StalenessThresholdDays"", ""BlockedStalenessThresholdDays"", ""ProcessBehaviourChartBaselineStartDate"", ""ProcessBehaviourChartBaselineEndDate"", ""EstimationAdditionalFieldDefinitionId"", ""EstimationUnit"", ""UseNonNumericEstimation"", ""EstimationCategoryValues"", ""ParentOverrideAdditionalFieldDefinitionId"", ""ParentSources"", ""EstimationSource"", ""ParentOverrideSource"", NULL, NULL, ""FeatureWIP"", ""AutomaticallyAdjustFeatureWIP"", ""UseFixedDatesForThroughput"", ""ThroughputHistoryStartDate"", ""ThroughputHistoryEndDate"", ""ThroughputHistory"", ""ForecastFilterRuleSetJson""
FROM ""Teams"";");

        migrationBuilder.Sql(@"INSERT INTO ""Units"" (""LevelId"", ""Kind"", ""Id"", ""ConcurrencyToken"", ""Name"", ""DataRetrievalValue"", ""UpdateTime"", ""WorkItemTypes"", ""ItemTypeSubset"", ""NeedsItemTypes"", ""WorkItemTypesAsWritten"", ""ToDoStates"", ""DoingStates"", ""DoneStates"", ""ServiceLevelExpectationProbability"", ""ServiceLevelExpectationRange"", ""SystemWIPLimit"", ""WorkTrackingSystemConnectionId"", ""WaitStates"", ""BlockedRuleSetJson"", ""StateMappings"", ""CycleTimeDefinitions"", ""DoneItemsCutoffDays"", ""StalenessThresholdDays"", ""BlockedStalenessThresholdDays"", ""ProcessBehaviourChartBaselineStartDate"", ""ProcessBehaviourChartBaselineEndDate"", ""EstimationAdditionalFieldDefinitionId"", ""EstimationUnit"", ""UseNonNumericEstimation"", ""EstimationCategoryValues"", ""ParentOverrideAdditionalFieldDefinitionId"", ""ParentSources"", ""EstimationSource"", ""ParentOverrideSource"", ""DefaultAmountOfWorkItemsPerFeature"", ""InfersDefaultFeatureSize"", ""OwningTeamId"", ""OwningTeamLevelId"", ""FeatureOwnerAdditionalFieldDefinitionId"", ""SizeEstimateAdditionalFieldDefinitionId"", ""DependencyOverrideAdditionalFieldDefinitionId"", ""IgnoreDependencies"", ""UsePercentileToCalculateDefaultAmountOfWorkItems"", ""PercentileHistoryInDays"", ""DefaultWorkItemPercentile"", ""OverrideRealChildCountStates"", ""ForecastInputFingerprint"", ""DependencyFieldSource"", ""FeatureOwnerFieldSource"", ""SizeEstimateFieldSource"")
SELECT 2, 'Portfolio', ""Id"", ""ConcurrencyToken"", ""Name"", ""DataRetrievalValue"", ""UpdateTime"", ""WorkItemTypes"", ""ItemTypeSubset"", ""NeedsItemTypes"", ""WorkItemTypesAsWritten"", ""ToDoStates"", ""DoingStates"", ""DoneStates"", ""ServiceLevelExpectationProbability"", ""ServiceLevelExpectationRange"", ""SystemWIPLimit"", ""WorkTrackingSystemConnectionId"", ""WaitStates"", ""BlockedRuleSetJson"", ""StateMappings"", ""CycleTimeDefinitions"", ""DoneItemsCutoffDays"", ""StalenessThresholdDays"", ""BlockedStalenessThresholdDays"", ""ProcessBehaviourChartBaselineStartDate"", ""ProcessBehaviourChartBaselineEndDate"", ""EstimationAdditionalFieldDefinitionId"", ""EstimationUnit"", ""UseNonNumericEstimation"", ""EstimationCategoryValues"", ""ParentOverrideAdditionalFieldDefinitionId"", ""ParentSources"", ""EstimationSource"", ""ParentOverrideSource"", ""DefaultAmountOfWorkItemsPerFeature"", ""InfersDefaultFeatureSize"", ""OwningTeamId"", CASE WHEN ""OwningTeamId"" IS NULL THEN NULL ELSE 1 END, ""FeatureOwnerAdditionalFieldDefinitionId"", ""SizeEstimateAdditionalFieldDefinitionId"", ""DependencyOverrideAdditionalFieldDefinitionId"", ""IgnoreDependencies"", ""UsePercentileToCalculateDefaultAmountOfWorkItems"", ""PercentileHistoryInDays"", ""DefaultWorkItemPercentile"", ""OverrideRealChildCountStates"", ""ForecastInputFingerprint"", ""DependencyFieldSource"", ""FeatureOwnerFieldSource"", ""SizeEstimateFieldSource""
FROM ""Portfolios"";");

        migrationBuilder.DropForeignKey(
            name: "FK_DefaultSizeGuesses_Portfolios_PortfolioId",
            table: "DefaultSizeGuesses");

        migrationBuilder.DropForeignKey(
            name: "FK_Deliveries_Portfolios_PortfolioId",
            table: "Deliveries");

        migrationBuilder.DropForeignKey(
            name: "FK_FeatureBlockedTransitions_Portfolios_PortfolioId",
            table: "FeatureBlockedTransitions");

        migrationBuilder.DropForeignKey(
            name: "FK_FeaturePortfolio_Portfolios_PortfoliosId",
            table: "FeaturePortfolio");

        // A database that began before Portfolios were named so still holds the key FeatureProject had into them.
        migrationBuilder.Sql(@"ALTER TABLE ""FeaturePortfolio"" DROP CONSTRAINT IF EXISTS ""FK_FeatureProject_Projects_ProjectsId"";");

        migrationBuilder.DropForeignKey(
            name: "FK_FeatureWork_Teams_TeamId",
            table: "FeatureWork");

        migrationBuilder.DropForeignKey(
            name: "FK_ForecastBase_Teams_StartTeamId",
            table: "ForecastBase");

        migrationBuilder.DropForeignKey(
            name: "FK_ForecastBase_Teams_TeamId",
            table: "ForecastBase");

        migrationBuilder.DropForeignKey(
            name: "FK_ForecastFingerprints_Portfolios_PortfolioId",
            table: "ForecastFingerprints");

        migrationBuilder.DropForeignKey(
            name: "FK_LeafCapacities_Teams_TeamId",
            table: "LeafCapacities");

        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Portfolios_PortfolioId",
            table: "Reports");

        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Teams_TeamId",
            table: "Reports");

        migrationBuilder.DropForeignKey(
            name: "FK_SizingLogEntries_Teams_TeamId",
            table: "SizingLogEntries");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkItems_Teams_TeamId",
            table: "WorkItems");

        migrationBuilder.DropIndex(
            name: "IX_WorkItems_TeamId",
            table: "WorkItems");

        migrationBuilder.DropIndex(
            name: "IX_Reports_PortfolioId",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_Reports_TeamId",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_ForecastBase_StartTeamId",
            table: "ForecastBase");

        migrationBuilder.DropIndex(
            name: "IX_ForecastBase_TeamId",
            table: "ForecastBase");

        migrationBuilder.DropIndex(
            name: "IX_FeatureWork_TeamId",
            table: "FeatureWork");

        // The table was renamed from FeatureProject and kept that name's key, so the key is found by what it is.
        migrationBuilder.Sql(@"DO $$
DECLARE primary_key text;
BEGIN
    SELECT conname INTO primary_key FROM pg_constraint WHERE conrelid = '""FeaturePortfolio""'::regclass AND contype = 'p';
    IF primary_key IS NOT NULL THEN
        EXECUTE format('ALTER TABLE ""FeaturePortfolio"" DROP CONSTRAINT %I', primary_key);
    END IF;
END $$;");

        migrationBuilder.DropIndex(
            name: "IX_FeaturePortfolio_PortfoliosId",
            table: "FeaturePortfolio");

        migrationBuilder.DropIndex(
            name: "IX_Deliveries_PortfolioId",
            table: "Deliveries");

        migrationBuilder.AddColumn<int>(
            name: "TeamLevelId",
            table: "WorkItems",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "TeamLevelId",
            table: "SizingLogEntries",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "PortfolioLevelId",
            table: "Reports",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.AddColumn<int>(
            name: "TeamLevelId",
            table: "Reports",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "TeamLevelId",
            table: "LeafCapacities",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "PortfolioLevelId",
            table: "ForecastFingerprints",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.AddColumn<int>(
            name: "StartTeamLevelId",
            table: "ForecastBase",
            type: "integer",
            nullable: true,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "TeamLevelId",
            table: "ForecastBase",
            type: "integer",
            nullable: true,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "TeamLevelId",
            table: "FeatureWork",
            type: "integer",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddColumn<int>(
            name: "PortfoliosLevelId",
            table: "FeaturePortfolio",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.AddColumn<int>(
            name: "PortfolioLevelId",
            table: "FeatureBlockedTransitions",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.AddColumn<int>(
            name: "PortfolioLevelId",
            table: "Deliveries",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.AddColumn<int>(
            name: "PortfolioLevelId",
            table: "DefaultSizeGuesses",
            type: "integer",
            nullable: false,
            defaultValue: 2);

        migrationBuilder.AddPrimaryKey(
            name: "PK_FeaturePortfolio",
            table: "FeaturePortfolio",
            columns: new[] { "FeaturesId", "PortfoliosLevelId", "PortfoliosId" });

        migrationBuilder.CreateTable(
            name: "UnitCounter",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false),
                Next = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UnitCounter", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "UnitFetchStates",
            columns: table => new
            {
                LevelId = table.Column<int>(type: "integer", nullable: false),
                UnitId = table.Column<int>(type: "integer", nullable: false),
                Fingerprint = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UnitFetchStates", x => new { x.LevelId, x.UnitId });
                table.ForeignKey(
                    name: "FK_UnitFetchStates_Units_LevelId_UnitId",
                    columns: x => new { x.LevelId, x.UnitId },
                    principalTable: "Units",
                    principalColumns: new[] { "LevelId", "Id" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UnitRefinementSettings",
            columns: table => new
            {
                TeamId = table.Column<int>(type: "integer", nullable: false),
                RefinementSettings = table.Column<string>(type: "text", nullable: true),
                TeamLevelId = table.Column<int>(type: "integer", nullable: false, defaultValue: 1)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UnitRefinementSettings", x => x.TeamId);
                table.CheckConstraint("CK_UnitRefinementSettings_TeamLevelId", "\"TeamLevelId\" = 1");
                table.ForeignKey(
                    name: "FK_UnitRefinementSettings_Units_TeamLevelId_TeamId",
                    columns: x => new { x.TeamLevelId, x.TeamId },
                    principalTable: "Units",
                    principalColumns: new[] { "LevelId", "Id" },
                    onDelete: ReferentialAction.Cascade);
            });

        // The next unit number lies above every number a row ever named, kept or deleted, so no old reference can come to name a new unit.
        migrationBuilder.Sql(@"INSERT INTO ""UnitCounter"" (""Id"", ""Next"")
SELECT 1, 1 + MAX(""Number"") FROM (
    SELECT 0 AS ""Number""
    UNION ALL SELECT MAX(""Id"") FROM ""Teams""
    UNION ALL SELECT MAX(""Id"") FROM ""Portfolios""
    UNION ALL SELECT MAX(""OwningTeamId"") FROM ""Portfolios""
    UNION ALL SELECT MAX(""TeamId"") FROM ""WorkItems""
    UNION ALL SELECT MAX(""TeamId"") FROM ""SizingLogEntries""
    UNION ALL SELECT MAX(""TeamId"") FROM ""Reports""
    UNION ALL SELECT MAX(""PortfolioId"") FROM ""Reports""
    UNION ALL SELECT MAX(""TeamId"") FROM ""LeafCapacities""
    UNION ALL SELECT MAX(""PortfolioId"") FROM ""ForecastFingerprints""
    UNION ALL SELECT MAX(""TeamId"") FROM ""ForecastBase""
    UNION ALL SELECT MAX(""StartTeamId"") FROM ""ForecastBase""
    UNION ALL SELECT MAX(""TeamId"") FROM ""FeatureWork""
    UNION ALL SELECT MAX(""PortfoliosId"") FROM ""FeaturePortfolio""
    UNION ALL SELECT MAX(""PortfolioId"") FROM ""FeatureBlockedTransitions""
    UNION ALL SELECT MAX(""PortfolioId"") FROM ""Deliveries""
    UNION ALL SELECT MAX(""PortfolioId"") FROM ""DefaultSizeGuesses""
    UNION ALL SELECT MAX(""ScopeId"") FROM ""UserPermissions""
    UNION ALL SELECT MAX(""ScopeId"") FROM ""RbacGroupMappings""
    UNION ALL SELECT MAX(""ScopeId"") FROM ""ApiKeyPermissions""
    UNION ALL SELECT MAX(""OwnerId"") FROM ""BlockedCountSnapshots""
    UNION ALL SELECT MAX(""OwnerId"") FROM ""PercentilesOverTimeSnapshots""
    UNION ALL SELECT MAX(""OwnerId"") FROM ""ProcessBehaviorSnapshots""
    UNION ALL SELECT MAX(""OwnerId"") FROM ""WithinSleSnapshots""
    UNION ALL SELECT MAX(""EntityId"") FROM ""RefreshLogs""
    UNION ALL SELECT MAX(""UnitNumber"") FROM ""UnitTypeLossNotices""
    UNION ALL SELECT CAST(MAX(""last_value"") AS integer) FROM pg_sequences WHERE ""schemaname"" = current_schema() AND ""sequencename"" IN ('Teams_Id_seq', 'Portfolios_Id_seq')
) AS ""Named"";");

        migrationBuilder.Sql(@"INSERT INTO ""UnitFetchStates"" (""LevelId"", ""UnitId"", ""Fingerprint"")
SELECT 1, ""Id"", ""FetchFingerprint"" FROM ""Teams"" WHERE ""FetchFingerprint"" IS NOT NULL
UNION ALL
SELECT 2, ""Id"", ""FetchFingerprint"" FROM ""Portfolios"" WHERE ""FetchFingerprint"" IS NOT NULL;");

        migrationBuilder.Sql(@"INSERT INTO ""UnitRefinementSettings"" (""TeamId"", ""TeamLevelId"", ""RefinementSettings"")
SELECT ""Id"", 1, ""RefinementSettings"" FROM ""Teams"" WHERE ""RefinementSettings"" IS NOT NULL;");

        migrationBuilder.CreateIndex(
            name: "IX_WorkItems_TeamLevelId_TeamId",
            table: "WorkItems",
            columns: new[] { "TeamLevelId", "TeamId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_WorkItems_TeamLevelId",
            table: "WorkItems",
            sql: "\"TeamLevelId\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_SizingLogEntries_TeamLevelId_TeamId",
            table: "SizingLogEntries",
            columns: new[] { "TeamLevelId", "TeamId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_SizingLogEntries_TeamLevelId",
            table: "SizingLogEntries",
            sql: "\"TeamLevelId\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_PortfolioLevelId_PortfolioId",
            table: "Reports",
            columns: new[] { "PortfolioLevelId", "PortfolioId" });

        migrationBuilder.CreateIndex(
            name: "IX_Reports_TeamLevelId_TeamId",
            table: "Reports",
            columns: new[] { "TeamLevelId", "TeamId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_Reports_PortfolioLevelId",
            table: "Reports",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.AddCheckConstraint(
            name: "CK_Reports_TeamLevelId",
            table: "Reports",
            sql: "\"TeamLevelId\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_LeafCapacities_TeamLevelId_TeamId",
            table: "LeafCapacities",
            columns: new[] { "TeamLevelId", "TeamId" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_LeafCapacities_TeamLevelId",
            table: "LeafCapacities",
            sql: "\"TeamLevelId\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_ForecastFingerprints_PortfolioLevelId_PortfolioId",
            table: "ForecastFingerprints",
            columns: new[] { "PortfolioLevelId", "PortfolioId" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_ForecastFingerprints_PortfolioLevelId",
            table: "ForecastFingerprints",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_ForecastBase_StartTeamLevelId_StartTeamId",
            table: "ForecastBase",
            columns: new[] { "StartTeamLevelId", "StartTeamId" });

        migrationBuilder.CreateIndex(
            name: "IX_ForecastBase_TeamLevelId_TeamId",
            table: "ForecastBase",
            columns: new[] { "TeamLevelId", "TeamId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_ForecastBase_StartTeamLevelId",
            table: "ForecastBase",
            sql: "\"StartTeamLevelId\" IS NULL OR \"StartTeamLevelId\" = 1");

        migrationBuilder.AddCheckConstraint(
            name: "CK_ForecastBase_TeamLevelId",
            table: "ForecastBase",
            sql: "\"TeamLevelId\" IS NULL OR \"TeamLevelId\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_FeatureWork_TeamLevelId_TeamId",
            table: "FeatureWork",
            columns: new[] { "TeamLevelId", "TeamId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_FeatureWork_TeamLevelId",
            table: "FeatureWork",
            sql: "\"TeamLevelId\" = 1");

        migrationBuilder.CreateIndex(
            name: "IX_FeaturePortfolio_PortfoliosLevelId_PortfoliosId",
            table: "FeaturePortfolio",
            columns: new[] { "PortfoliosLevelId", "PortfoliosId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_FeaturePortfolio_PortfoliosLevelId",
            table: "FeaturePortfolio",
            sql: "\"PortfoliosLevelId\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_FeatureBlockedTransitions_PortfolioLevelId_PortfolioId",
            table: "FeatureBlockedTransitions",
            columns: new[] { "PortfolioLevelId", "PortfolioId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_FeatureBlockedTransitions_PortfolioLevelId",
            table: "FeatureBlockedTransitions",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_Deliveries_PortfolioLevelId_PortfolioId",
            table: "Deliveries",
            columns: new[] { "PortfolioLevelId", "PortfolioId" });

        migrationBuilder.AddCheckConstraint(
            name: "CK_Deliveries_PortfolioLevelId",
            table: "Deliveries",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_DefaultSizeGuesses_PortfolioLevelId_PortfolioId",
            table: "DefaultSizeGuesses",
            columns: new[] { "PortfolioLevelId", "PortfolioId" },
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "CK_DefaultSizeGuesses_PortfolioLevelId",
            table: "DefaultSizeGuesses",
            sql: "\"PortfolioLevelId\" = 2");

        migrationBuilder.CreateIndex(
            name: "IX_UnitRefinementSettings_TeamLevelId_TeamId",
            table: "UnitRefinementSettings",
            columns: new[] { "TeamLevelId", "TeamId" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_DefaultSizeGuesses_Units_PortfolioLevelId_PortfolioId",
            table: "DefaultSizeGuesses",
            columns: new[] { "PortfolioLevelId", "PortfolioId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Deliveries_Units_PortfolioLevelId_PortfolioId",
            table: "Deliveries",
            columns: new[] { "PortfolioLevelId", "PortfolioId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_FeatureBlockedTransitions_Units_PortfolioLevelId_PortfolioId",
            table: "FeatureBlockedTransitions",
            columns: new[] { "PortfolioLevelId", "PortfolioId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_FeaturePortfolio_Units_PortfoliosLevelId_PortfoliosId",
            table: "FeaturePortfolio",
            columns: new[] { "PortfoliosLevelId", "PortfoliosId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_FeatureWork_Units_TeamLevelId_TeamId",
            table: "FeatureWork",
            columns: new[] { "TeamLevelId", "TeamId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_ForecastBase_Units_StartTeamLevelId_StartTeamId",
            table: "ForecastBase",
            columns: new[] { "StartTeamLevelId", "StartTeamId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_ForecastBase_Units_TeamLevelId_TeamId",
            table: "ForecastBase",
            columns: new[] { "TeamLevelId", "TeamId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_ForecastFingerprints_Units_PortfolioLevelId_PortfolioId",
            table: "ForecastFingerprints",
            columns: new[] { "PortfolioLevelId", "PortfolioId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_LeafCapacities_Units_TeamLevelId_TeamId",
            table: "LeafCapacities",
            columns: new[] { "TeamLevelId", "TeamId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Units_PortfolioLevelId_PortfolioId",
            table: "Reports",
            columns: new[] { "PortfolioLevelId", "PortfolioId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Units_TeamLevelId_TeamId",
            table: "Reports",
            columns: new[] { "TeamLevelId", "TeamId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_SizingLogEntries_Units_TeamLevelId_TeamId",
            table: "SizingLogEntries",
            columns: new[] { "TeamLevelId", "TeamId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkItems_Units_TeamLevelId_TeamId",
            table: "WorkItems",
            columns: new[] { "TeamLevelId", "TeamId" },
            principalTable: "Units",
            principalColumns: new[] { "LevelId", "Id" },
            onDelete: ReferentialAction.Cascade);

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_DefaultSizeGuesses_Units_PortfolioLevelId_PortfolioId",
            table: "DefaultSizeGuesses");

        migrationBuilder.DropForeignKey(
            name: "FK_Deliveries_Units_PortfolioLevelId_PortfolioId",
            table: "Deliveries");

        migrationBuilder.DropForeignKey(
            name: "FK_FeatureBlockedTransitions_Units_PortfolioLevelId_PortfolioId",
            table: "FeatureBlockedTransitions");

        migrationBuilder.DropForeignKey(
            name: "FK_FeaturePortfolio_Units_PortfoliosLevelId_PortfoliosId",
            table: "FeaturePortfolio");

        migrationBuilder.DropForeignKey(
            name: "FK_FeatureWork_Units_TeamLevelId_TeamId",
            table: "FeatureWork");

        migrationBuilder.DropForeignKey(
            name: "FK_ForecastBase_Units_StartTeamLevelId_StartTeamId",
            table: "ForecastBase");

        migrationBuilder.DropForeignKey(
            name: "FK_ForecastBase_Units_TeamLevelId_TeamId",
            table: "ForecastBase");

        migrationBuilder.DropForeignKey(
            name: "FK_ForecastFingerprints_Units_PortfolioLevelId_PortfolioId",
            table: "ForecastFingerprints");

        migrationBuilder.DropForeignKey(
            name: "FK_LeafCapacities_Units_TeamLevelId_TeamId",
            table: "LeafCapacities");

        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Units_PortfolioLevelId_PortfolioId",
            table: "Reports");

        migrationBuilder.DropForeignKey(
            name: "FK_Reports_Units_TeamLevelId_TeamId",
            table: "Reports");

        migrationBuilder.DropForeignKey(
            name: "FK_SizingLogEntries_Units_TeamLevelId_TeamId",
            table: "SizingLogEntries");

        migrationBuilder.DropForeignKey(
            name: "FK_WorkItems_Units_TeamLevelId_TeamId",
            table: "WorkItems");

        migrationBuilder.DropTable(
            name: "UnitCounter");

        migrationBuilder.DropTable(
            name: "UnitFetchStates");

        migrationBuilder.DropTable(
            name: "UnitRefinementSettings");

        migrationBuilder.DropTable(
            name: "Units");

        migrationBuilder.DropIndex(
            name: "IX_WorkItems_TeamLevelId_TeamId",
            table: "WorkItems");

        migrationBuilder.DropCheckConstraint(
            name: "CK_WorkItems_TeamLevelId",
            table: "WorkItems");

        migrationBuilder.DropIndex(
            name: "IX_SizingLogEntries_TeamLevelId_TeamId",
            table: "SizingLogEntries");

        migrationBuilder.DropCheckConstraint(
            name: "CK_SizingLogEntries_TeamLevelId",
            table: "SizingLogEntries");

        migrationBuilder.DropIndex(
            name: "IX_Reports_PortfolioLevelId_PortfolioId",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_Reports_TeamLevelId_TeamId",
            table: "Reports");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Reports_PortfolioLevelId",
            table: "Reports");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Reports_TeamLevelId",
            table: "Reports");

        migrationBuilder.DropIndex(
            name: "IX_LeafCapacities_TeamLevelId_TeamId",
            table: "LeafCapacities");

        migrationBuilder.DropCheckConstraint(
            name: "CK_LeafCapacities_TeamLevelId",
            table: "LeafCapacities");

        migrationBuilder.DropIndex(
            name: "IX_ForecastFingerprints_PortfolioLevelId_PortfolioId",
            table: "ForecastFingerprints");

        migrationBuilder.DropCheckConstraint(
            name: "CK_ForecastFingerprints_PortfolioLevelId",
            table: "ForecastFingerprints");

        migrationBuilder.DropIndex(
            name: "IX_ForecastBase_StartTeamLevelId_StartTeamId",
            table: "ForecastBase");

        migrationBuilder.DropIndex(
            name: "IX_ForecastBase_TeamLevelId_TeamId",
            table: "ForecastBase");

        migrationBuilder.DropCheckConstraint(
            name: "CK_ForecastBase_StartTeamLevelId",
            table: "ForecastBase");

        migrationBuilder.DropCheckConstraint(
            name: "CK_ForecastBase_TeamLevelId",
            table: "ForecastBase");

        migrationBuilder.DropIndex(
            name: "IX_FeatureWork_TeamLevelId_TeamId",
            table: "FeatureWork");

        migrationBuilder.DropCheckConstraint(
            name: "CK_FeatureWork_TeamLevelId",
            table: "FeatureWork");

        migrationBuilder.DropPrimaryKey(
            name: "PK_FeaturePortfolio",
            table: "FeaturePortfolio");

        migrationBuilder.DropIndex(
            name: "IX_FeaturePortfolio_PortfoliosLevelId_PortfoliosId",
            table: "FeaturePortfolio");

        migrationBuilder.DropCheckConstraint(
            name: "CK_FeaturePortfolio_PortfoliosLevelId",
            table: "FeaturePortfolio");

        migrationBuilder.DropIndex(
            name: "IX_FeatureBlockedTransitions_PortfolioLevelId_PortfolioId",
            table: "FeatureBlockedTransitions");

        migrationBuilder.DropCheckConstraint(
            name: "CK_FeatureBlockedTransitions_PortfolioLevelId",
            table: "FeatureBlockedTransitions");

        migrationBuilder.DropIndex(
            name: "IX_Deliveries_PortfolioLevelId_PortfolioId",
            table: "Deliveries");

        migrationBuilder.DropCheckConstraint(
            name: "CK_Deliveries_PortfolioLevelId",
            table: "Deliveries");

        migrationBuilder.DropIndex(
            name: "IX_DefaultSizeGuesses_PortfolioLevelId_PortfolioId",
            table: "DefaultSizeGuesses");

        migrationBuilder.DropCheckConstraint(
            name: "CK_DefaultSizeGuesses_PortfolioLevelId",
            table: "DefaultSizeGuesses");

        migrationBuilder.DropColumn(
            name: "TeamLevelId",
            table: "WorkItems");

        migrationBuilder.DropColumn(
            name: "TeamLevelId",
            table: "SizingLogEntries");

        migrationBuilder.DropColumn(
            name: "PortfolioLevelId",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "TeamLevelId",
            table: "Reports");

        migrationBuilder.DropColumn(
            name: "TeamLevelId",
            table: "LeafCapacities");

        migrationBuilder.DropColumn(
            name: "PortfolioLevelId",
            table: "ForecastFingerprints");

        migrationBuilder.DropColumn(
            name: "StartTeamLevelId",
            table: "ForecastBase");

        migrationBuilder.DropColumn(
            name: "TeamLevelId",
            table: "ForecastBase");

        migrationBuilder.DropColumn(
            name: "TeamLevelId",
            table: "FeatureWork");

        migrationBuilder.DropColumn(
            name: "PortfoliosLevelId",
            table: "FeaturePortfolio");

        migrationBuilder.DropColumn(
            name: "PortfolioLevelId",
            table: "FeatureBlockedTransitions");

        migrationBuilder.DropColumn(
            name: "PortfolioLevelId",
            table: "Deliveries");

        migrationBuilder.DropColumn(
            name: "PortfolioLevelId",
            table: "DefaultSizeGuesses");

        migrationBuilder.AlterColumn<string>(
            name: "Key",
            table: "Levels",
            type: "text",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AlterColumn<string>(
            name: "LevelKey",
            table: "ConnectionLevelMappings",
            type: "text",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "integer");

        migrationBuilder.AddPrimaryKey(
            name: "PK_FeaturePortfolio",
            table: "FeaturePortfolio",
            columns: new[] { "FeaturesId", "PortfoliosId" });

        migrationBuilder.CreateIndex(
            name: "IX_WorkItems_TeamId",
            table: "WorkItems",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_PortfolioId",
            table: "Reports",
            column: "PortfolioId");

        migrationBuilder.CreateIndex(
            name: "IX_Reports_TeamId",
            table: "Reports",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_ForecastBase_StartTeamId",
            table: "ForecastBase",
            column: "StartTeamId");

        migrationBuilder.CreateIndex(
            name: "IX_ForecastBase_TeamId",
            table: "ForecastBase",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_FeatureWork_TeamId",
            table: "FeatureWork",
            column: "TeamId");

        migrationBuilder.CreateIndex(
            name: "IX_FeaturePortfolio_PortfoliosId",
            table: "FeaturePortfolio",
            column: "PortfoliosId");

        migrationBuilder.CreateIndex(
            name: "IX_Deliveries_PortfolioId",
            table: "Deliveries",
            column: "PortfolioId");

        migrationBuilder.AddForeignKey(
            name: "FK_DefaultSizeGuesses_Portfolios_PortfolioId",
            table: "DefaultSizeGuesses",
            column: "PortfolioId",
            principalTable: "Portfolios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Deliveries_Portfolios_PortfolioId",
            table: "Deliveries",
            column: "PortfolioId",
            principalTable: "Portfolios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_FeatureBlockedTransitions_Portfolios_PortfolioId",
            table: "FeatureBlockedTransitions",
            column: "PortfolioId",
            principalTable: "Portfolios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_FeaturePortfolio_Portfolios_PortfoliosId",
            table: "FeaturePortfolio",
            column: "PortfoliosId",
            principalTable: "Portfolios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_FeatureWork_Teams_TeamId",
            table: "FeatureWork",
            column: "TeamId",
            principalTable: "Teams",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_ForecastBase_Teams_StartTeamId",
            table: "ForecastBase",
            column: "StartTeamId",
            principalTable: "Teams",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_ForecastBase_Teams_TeamId",
            table: "ForecastBase",
            column: "TeamId",
            principalTable: "Teams",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_ForecastFingerprints_Portfolios_PortfolioId",
            table: "ForecastFingerprints",
            column: "PortfolioId",
            principalTable: "Portfolios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_LeafCapacities_Teams_TeamId",
            table: "LeafCapacities",
            column: "TeamId",
            principalTable: "Teams",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Portfolios_PortfolioId",
            table: "Reports",
            column: "PortfolioId",
            principalTable: "Portfolios",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Reports_Teams_TeamId",
            table: "Reports",
            column: "TeamId",
            principalTable: "Teams",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_SizingLogEntries_Teams_TeamId",
            table: "SizingLogEntries",
            column: "TeamId",
            principalTable: "Teams",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_WorkItems_Teams_TeamId",
            table: "WorkItems",
            column: "TeamId",
            principalTable: "Teams",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

    }
}
