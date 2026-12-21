using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Auth;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Models.Refinement;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Models.UsageData;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.Refinement.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using static Lighthouse.Backend.Tests.Architecture.DataOwnership.OwningContext;

namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Who owns each table of the database: one entry per mapped table, the owning context and the aggregate it belongs to.
    /// Ownership is logical only: the tables stay in one database, and foreign keys and cascades stay. A table that moves to
    /// another context is changed here and in the ownership table of ARCHITECTURE.md section 8 in the same change.
    /// </summary>
    public static class TableOwnership
    {
        public static IReadOnlyList<TableOwnershipEntry> Entries { get; } =
        [
            // Organisation set-up
            TableOwnershipEntry.Of<Team>(OrganisationSetup, "Unit (Team root)"),
            TableOwnershipEntry.Of<Portfolio>(OrganisationSetup, "Unit (Portfolio root)"),
            TableOwnershipEntry.Of<Unit>(OrganisationSetup, "Unit (one table for every level)"),
            TableOwnershipEntry.Of<UnitCounter>(OrganisationSetup, "Unit numbers"),
            TableOwnershipEntry.Of<ItemMovedAtUpgradeRecord>(OrganisationSetup, "Items the upgrade moved"),
            TableOwnershipEntry.Of<AppSetting>(OrganisationSetup, "Single-row settings"),
            TableOwnershipEntry.Of<OptionalFeature>(OrganisationSetup, "Single-row settings"),
            TableOwnershipEntry.Of<TerminologyEntry>(OrganisationSetup, "Single-row settings"),
            TableOwnershipEntry.Of<BlackoutPeriod>(OrganisationSetup, "Blackout period"),
            TableOwnershipEntry.Of<RecurringBlackoutRule>(OrganisationSetup, "Recurring blackout rule"),
            TableOwnershipEntry.Of<OrganisationStructureRecord>(OrganisationSetup, "Organisation structure"),
            TableOwnershipEntry.Of<LevelRecord>(OrganisationSetup, "Organisation structure"),
            TableOwnershipEntry.Of<UnitTypeLossNotice>(OrganisationSetup, "Organisation structure"),
            TableOwnershipEntry.Of<UpgradeNoteDismissalRecord>(OrganisationSetup, "Organisation structure"),
            TableOwnershipEntry.Of<ConnectionMappingRecord>(OrganisationSetup, "Connection mapping"),
            TableOwnershipEntry.Of<ConnectionLevelMappingRecord>(OrganisationSetup, "Connection level mapping"),
            TableOwnershipEntry.Of<StoredLevelDefaults>(OrganisationSetup, "Level defaults"),

            // Tracker integration
            TableOwnershipEntry.Of<WorkTrackingSystemConnection>(TrackerIntegration, "Connection"),
            TableOwnershipEntry.Of<WorkTrackingSystemConnectionOption>(TrackerIntegration, "Connection"),
            TableOwnershipEntry.Of<AdditionalFieldDefinition>(TrackerIntegration, "Connection"),
            TableOwnershipEntry.Of<WriteBackMappingDefinition>(TrackerIntegration, "Connection"),
            TableOwnershipEntry.Of<OAuthCredential>(TrackerIntegration, "OAuth credential (by connection id)"),
            TableOwnershipEntry.Of<ConnectionHealthVerdict>(TrackerIntegration, "Connection health verdict (by connection id)"),

            // Work Items
            TableOwnershipEntry.Of<Feature>(WorkItems, "Item"),
            TableOwnershipEntry.Of<WorkItem>(WorkItems, "Item"),
            TableOwnershipEntry.Of<FeatureWork>(WorkItems, "Item"),
            TableOwnershipEntry.Of<UnitFetchState>(WorkItems, "Refresh state of a unit (by level and number)"),
            TableOwnershipEntry.Of<FeatureDependencyReference>(WorkItems, "Item"),
            TableOwnershipEntry.OfJoin("FeaturePortfolio", WorkItems, "Item"),
            TableOwnershipEntry.Of<WorkItemStateTransition>(WorkItems, "Item history (by item id)"),
            TableOwnershipEntry.Of<FeatureStateTransition>(WorkItems, "Item history (by item id)"),
            TableOwnershipEntry.Of<WorkItemBlockedTransition>(WorkItems, "Item history (by item id)"),
            TableOwnershipEntry.Of<FeatureBlockedTransition>(WorkItems, "Item history (by item id)"),
            TableOwnershipEntry.Of<RefreshLog>(WorkItems, "Refresh log"),
            TableOwnershipEntry.Of<DefaultSizeGuess>(WorkItems, "Default size guess"),

            // Forecasting
            TableOwnershipEntry.Of<Lighthouse.Backend.Models.Forecast.ForecastBase>(Forecasting, "Forecast of an item"),
            TableOwnershipEntry.Of<Lighthouse.Backend.Models.Forecast.WhenForecast>(Forecasting, "Forecast of an item"),
            TableOwnershipEntry.Of<Lighthouse.Backend.Models.Forecast.StartForecast>(Forecasting, "Forecast of an item"),
            TableOwnershipEntry.Of<Lighthouse.Backend.Models.Forecast.IndividualSimulationResult>(Forecasting, "Forecast of an item"),
            TableOwnershipEntry.Of<LeafCapacity>(Forecasting, "Leaf capacity (by unit id)"),
            TableOwnershipEntry.Of<ForecastFingerprint>(Forecasting, "Forecast fingerprint (by unit id)"),

            // Promises
            TableOwnershipEntry.Of<Delivery>(Promises, "Delivery"),
            TableOwnershipEntry.Of<DeliveryFeature>(Promises, "Delivery"),
            TableOwnershipEntry.Of<DeliveryClosureRecord>(Promises, "Delivery record (by delivery id)"),
            TableOwnershipEntry.Of<DeliveryNote>(Promises, "Delivery record (by delivery id)"),
            TableOwnershipEntry.Of<DeliveryMetricSnapshot>(Promises, "Delivery metric snapshot (append-only)"),

            // Flow metrics
            TableOwnershipEntry.Of<BlockedCountSnapshot>(FlowMetrics, "Daily snapshot (append-only)"),
            TableOwnershipEntry.Of<PercentilesOverTimeSnapshot>(FlowMetrics, "Daily snapshot (append-only)"),
            TableOwnershipEntry.Of<ProcessBehaviorSnapshot>(FlowMetrics, "Daily snapshot (append-only)"),
            TableOwnershipEntry.Of<WithinSleSnapshot>(FlowMetrics, "Daily snapshot (append-only)"),

            // Access
            TableOwnershipEntry.Of<UserProfile>(Access, "User profile"),
            TableOwnershipEntry.Of<UserPermission>(Access, "User profile"),
            TableOwnershipEntry.Of<ApiKey>(Access, "API key"),
            TableOwnershipEntry.Of<ApiKeyPermission>(Access, "API key"),
            TableOwnershipEntry.Of<RbacGroupMapping>(Access, "Group mapping"),
            TableOwnershipEntry.Of<EveryoneSignedInSetting>(Access, "Everyone-signed-in setting"),
            TableOwnershipEntry.Of<EmbedSessionToken>(Access, "Embed session token (by API key id)"),

            // Licensing
            TableOwnershipEntry.Of<LicenseInformation>(Licensing, "Licence"),

            // Refinement
            TableOwnershipEntry.Of<SizingLogEntry>(Refinement, "Sizing log (append-only, by unit id)"),
            TableOwnershipEntry.Of<UnitRefinementSettingsRecord>(Refinement, "Refinement settings of a Team (by level and number)"),

            // Reports
            TableOwnershipEntry.Of<Report>(Reports, "Report"),
            TableOwnershipEntry.Of<ReportNote>(Reports, "Report (note by report id)"),

            // Platform lane: composition-root infrastructure, no context
            TableOwnershipEntry.Of<UsageDataConsent>(OwningContext.Platform, "Usage data consent"),
        ];
    }
}
