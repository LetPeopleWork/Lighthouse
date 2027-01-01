using Lighthouse.Backend.Models;
namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>Why a type belongs to what its context publishes.</summary>
    internal enum ContractAdmission
    {
        /// <summary>Another context reaches it, and it is a shape rather than an algorithm: an interface, an enum, a record or struct holding no service, a class of constants, or an event the context publishes.</summary>
        Seed,

        /// <summary>A published type names it in its public signature, so it is published with it.</summary>
        Closure,
    }

    /// <summary>
    /// What each packaged context publishes for the other contexts, measured from the compiled code before anything moves:
    /// one entry per type, with its context, the namespace it lives in today, the Contracts namespace of its context it moves
    /// into, and why it is published. Names are strings, so the map holds before, during and after the moves; the compiled code
    /// decides whether it is right. Types another context reaches that are algorithms, not shapes, stay where they are and are
    /// listed apart with the reason.
    /// </summary>
    internal static class ContextContractsMembership
    {
        // A property, not a constant: the move laws of earlier moves read every constant string of the test assembly as a rule
        // pattern, and this one names the modules root without being a rule.
        public static string TheModulesRoot => string.Join('.', "Lighthouse.Backend", "Modules");

        public static IReadOnlyList<string> TheContexts { get; } =
        [
            "Access",
            "FlowMetrics",
            "Forecasting",
            "Licensing",
            "OrganisationSetup",
            "Promises",
            "Refinement",
            "Reports",
            "TrackerIntegration",
            "WorkItems",
        ];

        public static IReadOnlyList<(MovingType Type, ContractAdmission Admission)> Entries { get; } =
        [
            Seed("IAuthModeResolver", "Access", "Application"),
            Seed("IRbacAdministrationService", "Access", "Application"),
            Seed("IHowManyForecaster", "FlowMetrics", "Application"),
            Seed("IThroughputFilter", "FlowMetrics", "Application"),
            Seed("ILeafUnitCreatedItems", "FlowMetrics", "Application"),
            Seed("ISleRisk", "FlowMetrics", "Application"),
            Seed("IUnitMetrics", "FlowMetrics", "Application"),
            Seed("IUnitThroughput", "FlowMetrics", "Application"),
            Seed("IUpperUnitItems", "FlowMetrics", "Application"),
            Seed("ILeafUnitItems", "FlowMetrics", "Application"),
            Closure("CycleTimeFeature", "FlowMetrics", "Application"),
            Closure("CycleTimeWorkItem", "FlowMetrics", "Application"),
            Closure("OutlierVerdict", "FlowMetrics", "Application"),
            Closure("UpperNaturalProcessLimit", "FlowMetrics", "Domain"),
            Seed("IForecastFilterRuleService", "Forecasting", "Application"),
            Seed("ForecastParts", "Forecasting", "Application"),
            Seed("IHowManySimulation", "Forecasting", "Application"),
            Seed("IItemForecastReader", "Forecasting", "Application"),
            Seed("DefaultFreeTierLimit", "Licensing", "Domain"),
            Seed("ILicenseService", "Licensing", "Application"),
            Seed("IAppSettingService", "OrganisationSetup", "Application"),
            Seed("IBlackoutPeriodService", "OrganisationSetup", "Application"),
            Seed("IFeatureOrdering", "OrganisationSetup", "Application"),
            Seed("IConnectionReader", "TrackerIntegration", "Application"),
            Seed("IConnectionStore", "TrackerIntegration", "Application"),
            Seed("IDeliveryForecastPublisher", "TrackerIntegration", "Application"),
            Seed("IDeliverySourceProvider", "TrackerIntegration", "Application"),
            Seed("IDescriptionBlockMerger", "TrackerIntegration", "Application"),
            Seed("IFeatureSource", "TrackerIntegration", "Application"),
            Seed("IIncrementalSource", "TrackerIntegration", "Application"),
            Seed("IOAuthCredentialReader", "TrackerIntegration", "Application"),
            Seed("IPredefinedAdditionalFields", "TrackerIntegration", "Application"),
            Seed("IWorkTrackingConnector", "TrackerIntegration", "Application"),
            Seed("IWorkTrackingConnectorFactory", "TrackerIntegration", "Application"),
            Seed("IWriteBackTarget", "TrackerIntegration", "Application"),
            Seed("IBlockedItemService", "WorkItems", "Application"),
            Seed("IRuleEvaluator`1", "WorkItems", "Application"),
            Seed("IRuleFieldProvider`1", "WorkItems", "Application"),
            Seed("IWhatTheForecastWaitsFor", "WorkItems", "Application.Dependencies"),
            Event("FeatureBlocked", "WorkItems"),
            Event("FeatureUnblocked", "WorkItems"),
            Event("ItemLeftUpperUnit", "WorkItems"),
            Event("UnitItemsRefreshed", "WorkItems"),
            Event("TeamDataRefreshed", "WorkItems"),
            Event("WorkItemBecameStale", "WorkItems"),
            Event("WorkItemBlocked", "WorkItems"),
            Event("WorkItemTransitioned", "WorkItems"),
            Event("WorkItemUnblocked", "WorkItems"),
            Event("PortfolioForecastsUpdated", "Forecasting"),
            Event("ForecastRoundFinished", "Forecasting"),
            Event("BlackoutConfigurationChanged", "OrganisationSetup"),
            Event("ConnectionFetchShapeChanged", "OrganisationSetup"),
            Event("FeatureOrderingPolicyChanged", "OrganisationSetup"),
            Event("FeatureRankChanged", "OrganisationSetup"),
            Event("LevelFreshnessChanged", "OrganisationSetup"),
            Event("LevelIntroduced", "OrganisationSetup"),
            Event("LevelRemoved", "OrganisationSetup"),
            Event("LevelRenamed", "OrganisationSetup"),
            Event("UnitCreated", "OrganisationSetup"),
            Event("UnitDeleted", "OrganisationSetup"),
            Event("UnitRefreshRequested", "OrganisationSetup"),
            Seed("IDataFreshnessPolicy", "OrganisationSetup", "Application"),
            Seed("IOrganisationStructureQuery", "OrganisationSetup", "Application.Structure"),
            Closure("ConnectionMappingView", "OrganisationSetup", "Application.Structure"),
            Closure("LevelMappedOn", "OrganisationSetup", "Application.Structure"),
            Seed("LevelView", "OrganisationSetup", "Application.Structure"),
            Seed("OrganisationStructureView", "OrganisationSetup", "Application.Structure"),
            Seed("StructureRead", "OrganisationSetup", "Application.Structure"),
            Seed("UnitView", "OrganisationSetup", "Application.Units"),
            Closure("UpgradeNotesView", "OrganisationSetup", "Application.Structure"),
            Closure("NeedsItemTypesNote", "OrganisationSetup", "Application.Structure"),
            Closure("TypeOnBothLevelsNote", "OrganisationSetup", "Application.Structure"),
            Closure("MovedItemNote", "OrganisationSetup", "Application.Structure"),
        ];

        /// <summary>Types that were created in their context's Contracts and so never move: they are published, but no rule that follows a move looks at them.</summary>
        public static IReadOnlyList<(MovingType Type, ContractAdmission Admission)> PublishedInPlace { get; } =
        [
            InPlace("IUnitReader", "OrganisationSetup", ContractAdmission.Seed),
            InPlace("UnitKey", "Access", ContractAdmission.Seed),
            InPlace("IUnitsOpenToReaderQuery", "Access", ContractAdmission.Seed),
            InPlace("UnitsOpenToReader", "Access", ContractAdmission.Closure),
            InPlace("IFlowItemKey", "FlowMetrics", ContractAdmission.Seed),
            InPlace("LevelPosition", "OrganisationSetup", ContractAdmission.Seed),
            InPlace("LevelReach", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("ConnectionOptionInput", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("Tracker", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("ConnectionKey", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("IConnectionAddress", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("IConnectionCheck", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("IConnectionKey", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("IOfferedTrackers", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("IUnreadableItemSource", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("ItemRead`1", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("UnreadableItem", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("IConnectionCredentials", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("CredentialReentry", "TrackerIntegration", ContractAdmission.Seed),
            InPlace("IUnitStore", "OrganisationSetup", ContractAdmission.Seed),
            InPlace("IAllowedFolders", "OrganisationSetup", ContractAdmission.Seed),
            InPlace("IFeatureWorkReader", "WorkItems", ContractAdmission.Seed),
            InPlace("IManualFeatureOrder", "WorkItems", ContractAdmission.Seed),
            InPlace("IBackdatedBlockedSpells", "WorkItems", ContractAdmission.Seed),
            InPlace("IUnitRefresh", "WorkItems", ContractAdmission.Seed),
            InPlace("UnitNameAndCutoff", "OrganisationSetup", ContractAdmission.Seed),
            InPlace("UnitNames", "OrganisationSetup", ContractAdmission.Closure),
            InPlace("LevelAboveUnit", "OrganisationSetup", ContractAdmission.Closure),
            InPlace("UnitOwnedFields", "OrganisationSetup", ContractAdmission.Closure),
            InPlace("CalendarWriteOutcome`1", "OrganisationSetup", ContractAdmission.Closure),
            InPlace("UnitsHeldOn", "OrganisationSetup", ContractAdmission.Closure),
            InPlace("ConnectionUnitCount", "OrganisationSetup", ContractAdmission.Closure),
            InPlace("Throughput", "FlowMetrics", ContractAdmission.Closure),
            InPlace("FilteredThroughput", "FlowMetrics", ContractAdmission.Seed),
            InPlace("ITeamForecastWindow", "FlowMetrics", ContractAdmission.Seed),
            InPlace("ForecastThroughputStatus", "Forecasting", ContractAdmission.Seed),
            InPlace("ForecastWindow", "Forecasting", ContractAdmission.Closure),
            InPlace("ILeafCapacityStore", "Forecasting", ContractAdmission.Seed),
            InPlace("LeafCapacityView", "Forecasting", ContractAdmission.Seed),
            InPlace("LeafCapacityValues", "Forecasting", ContractAdmission.Closure),
            InPlace("CapacityStaging", "Forecasting", ContractAdmission.Closure),
            InPlace("IForecastThroughput", "Forecasting", ContractAdmission.Seed),
            InPlace("NoForecastReason", "Forecasting", ContractAdmission.Seed),
            InPlace("CompletionOutlook", "Forecasting", ContractAdmission.Seed),
            InPlace("ForecastRow", "Forecasting", ContractAdmission.Closure),
            InPlace("IUpperItemOutlookReader", "Forecasting", ContractAdmission.Seed),
            InPlace("UpperItemOutlook", "Forecasting", ContractAdmission.Seed),
            InPlace("ItemsHeldByUnit", "Forecasting", ContractAdmission.Closure),
        ];

        /// <summary>Types another context reaches that hold behaviour, so they are not published; each such edge is listed by the contracts rule with its owner.</summary>
        public static IReadOnlyList<string> ReachedButNotPublished { get; } =
        [
            "Lighthouse.Backend.Modules.TrackerIntegration.Contracts.TrackerNames",
            string.Join('.', TheModulesRoot, "Access.Application.CurrentUserProfileService"),
            string.Join('.', TheModulesRoot, "Access.Contracts.ChecksAccessItselfAttribute"),
            string.Join('.', TheModulesRoot, "Access.Contracts.NeedsRightAttribute"),
            string.Join('.', TheModulesRoot, "Access.Contracts.RequestCaller"),
            string.Join('.', TheModulesRoot, "Access.Contracts.UnitReadAttribute"),
            string.Join('.', TheModulesRoot, "Access.Contracts.UnitWriteAttribute"),
            string.Join('.', TheModulesRoot, "FlowMetrics.Domain.PercentileCalculator"),
            string.Join('.', TheModulesRoot, "Forecasting.Contracts.ItemOutlook"),
            string.Join('.', TheModulesRoot, "Forecasting.Contracts.OutlookDates"),
            string.Join('.', TheModulesRoot, "Licensing.Contracts.FreeTierAdditionalFields"),
            string.Join('.', TheModulesRoot, "OrganisationSetup.Domain.WeeklyRecurrence"),
            string.Join('.', TheModulesRoot, "TrackerIntegration.Domain.ParentSourceSelector"),
            string.Join('.', TheModulesRoot, "WorkItems.Application.FeatureFieldProvider"),
            string.Join('.', TheModulesRoot, "WorkItems.Application.RuleEvaluator`1"),
            string.Join('.', TheModulesRoot, "WorkItems.Domain.FetchFingerprint"),
        ];

        public static string ContractsOf(string context) => string.Join('.', TheModulesRoot, context, "Contracts");

        private static (MovingType Type, ContractAdmission Admission) InPlace(string name, string context, ContractAdmission admission)
            => (new MovingType(name, context, ContractsOf(context), ContractsOf(context)), admission);

        private static (MovingType Type, ContractAdmission Admission) Seed(string name, string context, string layer)
            => (new MovingType(name, context, string.Join('.', TheModulesRoot, context, layer), ContractsOf(context)), ContractAdmission.Seed);

        private static (MovingType Type, ContractAdmission Admission) Closure(string name, string context, string layer)
            => (new MovingType(name, context, string.Join('.', TheModulesRoot, context, layer), ContractsOf(context)), ContractAdmission.Closure);

        // Each event moves into the Contracts of the context that publishes it, even where today's publisher is code that
        // belongs to no context yet.
        private static (MovingType Type, ContractAdmission Admission) Event(string name, string publisher)
            => (new MovingType(name, publisher, string.Join('.', "Lighthouse.Backend.Models", "Events"), ContractsOf(publisher)), ContractAdmission.Seed);
    }
}
