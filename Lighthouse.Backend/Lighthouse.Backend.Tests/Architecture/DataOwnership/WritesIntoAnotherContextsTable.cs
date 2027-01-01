namespace Lighthouse.Backend.Tests.Architecture.DataOwnership
{
    /// <summary>
    /// Today's writes into a table another context owns, each line "writer -> entity". The rule compares these lists with the compiled code
    /// both ways, so a line is deleted when its writer stops writing and is never added without a decision to let that context write there.
    /// </summary>
    public static class WritesIntoAnotherContextsTable
    {
        public static IEnumerable<string> CrossContextWriters => [
            "Lighthouse.Backend.Modules.FlowMetrics.Application.UpperUnitItems -> Feature",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.LeafUnitItems -> Feature",
            "Lighthouse.Backend.Modules.FlowMetrics.Application.LeafUnitItems -> WorkItem",
            "Lighthouse.Backend.Modules.OrganisationSetup.Domain.ConnectionFieldDefaults -> WorkTrackingSystemConnection",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps.AzureDevOpsWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps.AzureDevOpsWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv.CsvWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv.CsvWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira.JiraWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira.JiraWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode.CardItem -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode.CardItem -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear.LinearWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear.LinearWorkTrackingConnector -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow.ServiceNowWorkItemMapper -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow.ServiceNowWorkItemMapper -> WorkItem",
            "Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.ServiceNow.ServiceNowWorkTrackingConnector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Domain.ParentSourceSelector -> Feature",
            "Lighthouse.Backend.Modules.TrackerIntegration.Domain.ParentSourceSelector -> WorkItem",
        ];

        public static IEnumerable<string> PlatformWritesByDesign => [
            "Lighthouse.Backend.Platform.DemoData.DemoDeliveries -> Delivery",
            "Lighthouse.Backend.Platform.DemoData.DemoDeliveries -> DeliveryMetricSnapshot",
            "Lighthouse.Backend.Platform.DemoData.DemoUnits -> Unit",
            "Lighthouse.Backend.Platform.Encryption.SecretCustodyService -> OAuthCredential",
            "Lighthouse.Backend.Platform.Encryption.SecretCustodyService -> WorkTrackingSystemConnectionOption",
            // The one row that holds the chosen log level. The platform lane may not call into a module to have it written.
            "Lighthouse.Backend.Platform.Logging.LogLevelStore -> AppSetting",
        ];

        public static IEnumerable<string> WritersNotYetInAModule => [
            // Stays on purpose: a new Delivery is built from the request, which a module may not know, so a service in Promises would only
            // pass on the one add and the one save.
            "Lighthouse.Backend.API.DeliveriesController -> Delivery",
            // The next three stay on purpose: they copy the saved settings from the request onto the unit. A module may not know the request,
            // so moving the copy would take a second settings type with the same fields and a second copy step.
            "Lighthouse.Backend.API.Helpers.PortfolioExtensions -> Portfolio",
            "Lighthouse.Backend.API.Helpers.PortfolioExtensions -> Unit",
            "Lighthouse.Backend.API.Helpers.TeamExtensions -> Unit",
        ];
    }
}
