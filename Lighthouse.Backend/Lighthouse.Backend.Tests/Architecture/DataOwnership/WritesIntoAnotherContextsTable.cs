namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Today's writes into a table another context owns, each line "writer -> entity". The rule compares these lists with the compiled code
    /// both ways, so a line is deleted when its writer stops writing and is never added without a decision to let that context write there.
    /// </summary>
    public static class WritesIntoAnotherContextsTable
    {
        public static IEnumerable<string> CrossContextWriters => [
            "Lighthouse.Backend.Modules.FlowMetrics.Application.Policies.DemoBlockedHistoryBackfillHandler -> FeatureBlockedTransition",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.Policies.DemoBlockedHistoryBackfillHandler -> WorkItemBlockedTransition",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.PortfolioMetricsService -> Feature",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.TeamMetricsService -> Feature",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.TeamMetricsService -> WorkItem",
            "Lighthouse.Backend.Modules.Forecasting.Adapters.Background.ForecastUpdater -> Team",
            "Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ForecastInputFingerprintStore -> Portfolio",
            "Lighthouse.Backend.Modules.OrganisationSetup.Application.FeatureRankSeeder -> Feature",
            "Lighthouse.Backend.Modules.OrganisationSetup.Application.FeatureRankingService -> Feature",
            "Lighthouse.Backend.Modules.OrganisationSetup.Domain.ConnectionFieldDefaults -> WorkTrackingSystemConnection",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps.AzureDevOpsWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps.AzureDevOpsWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv.CsvWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv.CsvWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira.JiraWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira.JiraWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear.LinearWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear.LinearWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow.ServiceNowWorkItemMapper -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow.ServiceNowWorkItemMapper -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow.ServiceNowWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Domain.ParentSourceSelector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Domain.ParentSourceSelector -> WorkItem",
            "Lighthouse.Backend.Modules.WorkItems.Application.WorkItemService -> Portfolio",
            "Lighthouse.Backend.Modules.WorkItems.Application.WorkItemService -> Team",
            "Lighthouse.Backend.Services.Implementation.Repositories.TeamRepository -> FeatureWork",
        ];

        public static IEnumerable<string> PlatformWritesByDesign => [
            "Lighthouse.Backend.Platform.DemoData.DemoDataService -> Delivery",
            "Lighthouse.Backend.Platform.DemoData.DemoDataService -> DeliveryMetricSnapshot",
            "Lighthouse.Backend.Platform.DemoData.DemoDataService -> Portfolio",
            "Lighthouse.Backend.Platform.DemoData.DemoDataService -> Team",
            "Lighthouse.Backend.Platform.Encryption.SecretCustodyService -> OAuthCredential",
            "Lighthouse.Backend.Platform.Encryption.SecretCustodyService -> WorkTrackingSystemConnectionOption",
        ];

        public static IEnumerable<string> WritersNotYetInAModule => [
            "Lighthouse.Backend.API.DeliveriesController -> Delivery",
            "Lighthouse.Backend.API.DeliveriesController -> DeliveryClosureRecord",
            "Lighthouse.Backend.API.DeliveryNotesController -> DeliveryNote",
            "Lighthouse.Backend.API.Helpers.NewAdditionalFieldTargets -> WriteBackMappingDefinition",
            "Lighthouse.Backend.API.Helpers.PortfolioExtensions -> Portfolio",
            "Lighthouse.Backend.API.Helpers.PortfolioExtensions -> Team",
            "Lighthouse.Backend.API.Helpers.TeamExtensions -> Portfolio",
            "Lighthouse.Backend.API.Helpers.TeamExtensions -> Team",
            "Lighthouse.Backend.API.PortfolioController -> Portfolio",
            "Lighthouse.Backend.API.PortfolioController -> Team",
            "Lighthouse.Backend.API.PortfoliosController -> Team",
            "Lighthouse.Backend.API.TeamController -> Portfolio",
            "Lighthouse.Backend.API.TeamController -> Team",
            "Lighthouse.Backend.API.TeamsController -> Portfolio",
            "Lighthouse.Backend.API.WorkTrackingSystemConnectionController -> AdditionalFieldDefinition",
            "Lighthouse.Backend.API.WorkTrackingSystemConnectionController -> WorkTrackingSystemConnection",
            "Lighthouse.Backend.API.WorkTrackingSystemConnectionController -> WriteBackMappingDefinition",
            "Lighthouse.Backend.Factories.DemoDataFactory -> Portfolio",
            "Lighthouse.Backend.Factories.DemoDataFactory -> Team",
            "Lighthouse.Backend.Factories.DemoDataFactory -> WorkTrackingSystemConnection",
            "Lighthouse.Backend.Factories.DemoDataFactory -> WorkTrackingSystemConnectionOption",
            "Lighthouse.Backend.Models.Forecast.ItemForecast -> StartForecast",
            "Lighthouse.Backend.Models.Forecast.ItemForecast -> WhenForecast",
            "Lighthouse.Backend.Services.Implementation.InProgressFeatureResolution -> WorkItem",
            "Lighthouse.Backend.Services.Implementation.OrphanedFeatureCleanupService -> Feature",
            "Lighthouse.Backend.Services.Implementation.OrphanedFeatureCleanupService -> FeatureWork",
            "Lighthouse.Backend.Services.Implementation.Repositories.EmbedSessionTokenRepository -> EmbedSessionToken",
            "Lighthouse.Backend.Services.Implementation.Repositories.ReportRepository -> Report",
            "Lighthouse.Backend.Services.Implementation.Repositories.ReportRepository -> ReportNote",
            "Lighthouse.Backend.Services.Implementation.Repositories.SizingLogRepository -> SizingLogEntry",
            "Lighthouse.Backend.Services.Implementation.Repositories.UsageDataConsentRepository -> UsageDataConsent",
            "Lighthouse.Backend.Services.Implementation.Seeding.ApiKeyOwnerReconciliationSeeder -> ApiKey",
            "Lighthouse.Backend.Services.Implementation.Seeding.AppSettingSeeder -> AppSetting",
            "Lighthouse.Backend.Services.Implementation.Seeding.CategoryListNormalisationSeeder+ListsSnapshot -> Portfolio",
            "Lighthouse.Backend.Services.Implementation.Seeding.CategoryListNormalisationSeeder+ListsSnapshot -> Team",
            "Lighthouse.Backend.Services.Implementation.Seeding.EveryoneSignedInSeeder -> EveryoneSignedInSetting",
            "Lighthouse.Backend.Services.Implementation.Seeding.OptionalFeatureSeeder -> OptionalFeature",
            "Lighthouse.Backend.Services.Implementation.Seeding.TerminologySeeder -> TerminologyEntry",
        ];
    }
}
