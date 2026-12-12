using Lighthouse.Backend.Data;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Modules.WorkItems.Domain;

namespace Lighthouse.Backend.Tests.TestHelpers
{
    /// <summary>
    /// Migration fixtures roll a database back to a HISTORICAL migration and then seed it through the
    /// CURRENT EF model. That combination has a standing trap: every column a later migration adds to a
    /// table one of those seeds touches is a column the historical schema does not have, and the insert
    /// dies with <c>table X has no column named Y</c> - in a fixture that has nothing to do with the
    /// change that added it.
    ///
    /// Adding the column for the duration of the seed and dropping it again before migrating forward
    /// keeps the historical schema honest for the migration actually under test, while letting the seed
    /// through. <c>BlockedRuleSetMigrationTests.EnsureLegacyColumnsHaveWorkingDefaultAsync</c> already
    /// does the same thing for the opposite case (a column the model has stopped declaring).
    ///
    /// <c>FetchFingerprint</c> was the first column added to Teams or Portfolios after the fixtures
    /// pinned their migration, and the first to hit this. Any future column on a table these
    /// fixtures seed has to be listed below - that is the price of seeding through the model rather than
    /// through raw SQL, and it is cheaper than hand-writing an insert for thirty NOT NULL columns across
    /// two providers.
    /// </summary>
    public static class HistoricalSchemaPatch
    {
        /// <param name="AddedByMigration">
        /// Suffix of the migration that adds the column. The patch is applied only while that migration
        /// is still pending, so a fixture pinned AFTER it is left alone.
        /// </param>
        /// <param name="PostgresType">Only for a column whose type no single name covers on both providers, such as a list.</param>
        /// <param name="Default">Only for a column the model reads back after an insert because it declares a default: the real migration gives it that default, so the patched column must too, or the read-back is NULL.</param>
        /// <param name="TableAddedByMigration">Only for a table a later migration created: a fixture pinned before it has no such table to patch.</param>
        private sealed record LaterColumn(string Table, string Column, string Type, string AddedByMigration, string? PostgresType = null, string? Default = null, string? TableAddedByMigration = null);

        private static readonly LaterColumn[] ColumnsAddedAfterTheseFixturesPinnedTheirSchema =
        [
            new("Teams", "FetchFingerprint", "TEXT", "AddFetchFingerprintToQueryOwners"),
            new("Portfolios", "FetchFingerprint", "TEXT", "AddFetchFingerprintToQueryOwners"),
            new("Portfolios", "DependencyOverrideAdditionalFieldDefinitionId", "INTEGER", "AddPortfolioDependencySettings"),
            new("Portfolios", "IgnoreDependencies", "boolean", "AddPortfolioDependencySettings"),
            new("Portfolios", "InfersDefaultFeatureSize", "boolean", "AddPortfolioInfersDefaultFeatureSize", Default: "TRUE"),
            new("Deliveries", "ArchivedOn", "timestamp with time zone", "AddDeliveryArchiveAndClosureRecord"),
            new("Deliveries", "SourceKey", "TEXT", "AddDeliverySourceBinding"),
            new("Deliveries", "SourceReference", "TEXT", "AddDeliverySourceBinding"),
            new("Deliveries", "SourceLastSyncedOn", "timestamp with time zone", "AddDeliverySourceBinding"),
            new("Deliveries", "SourceUnavailableReason", "INTEGER", "AddDeliverySourceBinding"),
            new("Deliveries", "PublishForecastToSource", "boolean", "AddDeliveryForecastPublishing"),
            new("Deliveries", "LastPublishRefusedOn", "timestamp with time zone", "AddDeliveryPublishRefusal"),
            new("Deliveries", "LastPublishRefusalReason", "TEXT", "AddDeliveryPublishRefusal"),
            new("Teams", "RefinementSettings", "TEXT", "AddRefinementSettingsToTeams"),
            new("Teams", "ParentOverrideSource", "INTEGER", "AddTeamsParentOverrideDefault"),
            new("WorkTrackingSystemConnections", "ParentOverrideForTeams", "INTEGER", "AddTeamsParentOverrideDefault"),
            new("Portfolios", "ParentOverrideSource", "INTEGER", "AddPortfoliosParentOverrideDefault"),
            new("WorkTrackingSystemConnections", "ParentOverrideForPortfolios", "INTEGER", "AddPortfoliosParentOverrideDefault"),
            new("Portfolios", "DependencyFieldSource", "INTEGER", "AddPortfoliosDependencyFieldDefault"),
            new("WorkTrackingSystemConnections", "DependencyFieldForPortfolios", "INTEGER", "AddPortfoliosDependencyFieldDefault"),
            new("Portfolios", "SizeEstimateFieldSource", "INTEGER", "AddPortfoliosSizeEstimateFieldDefault"),
            new("WorkTrackingSystemConnections", "SizeEstimateFieldForPortfolios", "INTEGER", "AddPortfoliosSizeEstimateFieldDefault"),
            new("Portfolios", "FeatureOwnerFieldSource", "INTEGER", "AddPortfoliosFeatureOwnerFieldDefault"),
            new("WorkTrackingSystemConnections", "FeatureOwnerFieldForPortfolios", "INTEGER", "AddPortfoliosFeatureOwnerFieldDefault"),
            new("Teams", "EstimationSource", "INTEGER", "AddEstimationDefaults"),
            new("Portfolios", "EstimationSource", "INTEGER", "AddEstimationDefaults"),
            new("WorkTrackingSystemConnections", "EstimationFieldForTeams", "INTEGER", "AddEstimationDefaults"),
            new("WorkTrackingSystemConnections", "EstimationUnitForTeams", "TEXT", "AddEstimationDefaults"),
            new("WorkTrackingSystemConnections", "UseNonNumericEstimationForTeams", "boolean", "AddEstimationDefaults"),
            new("WorkTrackingSystemConnections", "EstimationCategoryValuesForTeams", "TEXT", "AddEstimationDefaults", "text[]"),
            new("WorkTrackingSystemConnections", "EstimationFieldForPortfolios", "INTEGER", "AddEstimationDefaults"),
            new("WorkTrackingSystemConnections", "EstimationUnitForPortfolios", "TEXT", "AddEstimationDefaults"),
            new("WorkTrackingSystemConnections", "UseNonNumericEstimationForPortfolios", "boolean", "AddEstimationDefaults"),
            new("WorkTrackingSystemConnections", "EstimationCategoryValuesForPortfolios", "TEXT", "AddEstimationDefaults", "text[]"),
            new("Portfolios", "ForecastInputFingerprint", "TEXT", "AddForecastInputFingerprintAndRefreshLogSkipped"),
            new("Teams", "ParentSources", "TEXT", "AddParentSources"),
            new("Portfolios", "ParentSources", "TEXT", "AddParentSources"),
            new("WorkTrackingSystemConnections", "ParentSourcesForTeams", "TEXT", "AddParentSources"),
            new("WorkTrackingSystemConnections", "ParentSourcesForPortfolios", "TEXT", "AddParentSources"),
            new("Teams", "ItemTypeSubset", "TEXT", "AddUnitItemTypeSubsets", PostgresType: "text[]"),
            new("Teams", "NeedsItemTypes", "INTEGER", "AddUnitItemTypeSubsets", PostgresType: "boolean"),
            new("Teams", "WorkItemTypesAsWritten", "TEXT", "AddUnitItemTypeSubsets", PostgresType: "text[]"),
            new("Portfolios", "ItemTypeSubset", "TEXT", "AddUnitItemTypeSubsets", PostgresType: "text[]"),
            new("Portfolios", "NeedsItemTypes", "INTEGER", "AddUnitItemTypeSubsets", PostgresType: "boolean"),
            new("Portfolios", "WorkItemTypesAsWritten", "TEXT", "AddUnitItemTypeSubsets", PostgresType: "text[]"),
            new("ConnectionLevelMappings", "Origin", "TEXT", "AddConnectionLevelMappingOrigin", PostgresType: "text", Default: "'FilledFromUnits'", TableAddedByMigration: "AddOrganisationStructure"),
            new("ConnectionLevelMappings", "ConcurrencyToken", "TEXT", "AddConnectionLevelMappingOrigin", PostgresType: "uuid", TableAddedByMigration: "AddOrganisationStructure"),
            new("BlockedCountSnapshots", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddBlockedCountSnapshot"),
            new("PercentilesOverTimeSnapshots", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddPercentilesOverTimeSnapshot"),
            new("ProcessBehaviorSnapshots", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddProcessBehaviorSnapshot"),
            new("WithinSleSnapshots", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddWithinSleSnapshots"),
            new("UserPermissions", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddUserPermissions"),
            new("RbacGroupMappings", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddRbacGroupMappings"),
            new("ApiKeyPermissions", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddApiKeyPermissions"),
            new("RefreshLogs", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddRefreshLog"),
            new("UnitTypeLossNotices", "LevelId", "INTEGER", "AddLevelIdToUnitRows", TableAddedByMigration: "AddUnitItemTypeSubsets"),
        ];

        /// <summary>Call right after rolling back, before seeding through the EF model.</summary>
        public static Task AddColumnsTheCurrentModelExpectsAsync(LighthouseAppContext context)
            => ApplyAsync(context, column => "ALTER TABLE \"" + column.Table + "\" ADD COLUMN \"" + column.Column + "\" "
                + (context.Database.IsNpgsql() ? column.PostgresType ?? column.Type : column.Type) + " NULL"
                + (column.Default is null ? string.Empty : " DEFAULT " + column.Default));

        /// <summary>Call after seeding, before migrating forward - or the real migration re-adds the column and fails.</summary>
        public static Task RemoveColumnsTheCurrentModelExpectsAsync(LighthouseAppContext context)
            => ApplyAsync(context, column => "ALTER TABLE \"" + column.Table + "\" DROP COLUMN \"" + column.Column + "\"");

        // EF1002/EF1003 flag non-constant SQL text as an injection risk. Every fragment here comes from
        // the fixed table above, never from external input, and the statements are DDL with no values.
#pragma warning disable EF1002, EF1003
        private static async Task ApplyAsync(LighthouseAppContext context, Func<LaterColumn, string> statement)
        {
            var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();

            foreach (var column in ColumnsAddedAfterTheseFixturesPinnedTheirSchema
                .Where(column => pending.Exists(migration => migration.EndsWith(column.AddedByMigration, StringComparison.Ordinal)))
                .Where(column => column.TableAddedByMigration is null || !pending.Exists(migration => migration.EndsWith(column.TableAddedByMigration, StringComparison.Ordinal))))
            {
                await context.Database.ExecuteSqlRawAsync(statement(column));
            }
        }
#pragma warning restore EF1002, EF1003
    }
}
