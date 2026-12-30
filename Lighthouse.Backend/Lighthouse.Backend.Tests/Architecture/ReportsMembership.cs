namespace Lighthouse.Backend.Tests.Architecture
{
    /// <summary>The layer of the Reports module a moving type goes to.</summary>
    internal enum ReportsLayer
    {
        Domain,
        Application,
        ApplicationMetrics,
        AdaptersGraphQl,
        AdaptersPersistence,
    }

    /// <summary>The kind of file a target naming a moving Reports type lives in.</summary>
    internal enum ReportsTargetKind
    {
        Suppression,
        Analyser,
        CiSelection,
        TestBudget,
        HostUser,
        Stryker,
        LogOverride,
    }

    /// <summary>
    /// A type of the Reports module: found today in its old namespace, after the move in Lighthouse.Backend.Modules.Reports.Domain,
    /// .Application, .Application.Metrics, .Adapters.GraphQl or .Adapters.Persistence. File is the source file that declares it, which moves whole, so every type of one file
    /// has one layer. A port file declares a port interface and stays in Application with every record and enum it declares.
    /// </summary>
    internal sealed record ReportsType(string Name, ReportsLayer Layer, string OldNamespace, string File, bool InAPortFile)
    {
        public const string NewRootNamespace = "Lighthouse.Backend.Modules.Reports";

        public string NewNamespace => Layer switch
        {
            ReportsLayer.Domain => $"{NewRootNamespace}.Domain",
            ReportsLayer.Application => $"{NewRootNamespace}.Application",
            ReportsLayer.ApplicationMetrics => $"{NewRootNamespace}.Application.Metrics",
            ReportsLayer.AdaptersGraphQl => $"{NewRootNamespace}.Adapters.GraphQl",
            ReportsLayer.AdaptersPersistence => $"{NewRootNamespace}.Adapters.Persistence",
            _ => throw new ArgumentOutOfRangeException(nameof(Layer), Layer, "A Reports type goes to the Domain, the Application, the Application's Metrics, the GraphQL adapters or the persistence adapters."),
        };

        public string OldFullName => $"{OldNamespace}.{Name}";

        public string NewFullName => $"{NewNamespace}.{Name}";
    }

    /// <summary>A Reports type that stays where it is, with the part of the code that owns it and why it stays.</summary>
    internal sealed record ReportsTypeThatStays(string Name, string Namespace, string Owner, string Reason)
    {
        public string FullName => $"{Namespace}.{Name}";
    }

    /// <summary>
    /// A target in a suppression, analyser, CI-selection, test-budget, host-user, Stryker or log-override file that names a moving
    /// type. Target is written from the type's name on, without its namespace, so the entry holds before and after the move.
    /// </summary>
    internal sealed record ReportsTarget(string File, string Target, ReportsTargetKind Kind);

    /// <summary>
    /// The Reports module, measured from the compiled code: every type that moves into Lighthouse.Backend.Modules.Reports with its
    /// layer and old namespace, the Reports types that stay with their owner and reason, and the targets that name a moving type.
    /// A type is listed with its old namespace and found in that namespace or in its new one, so the map holds before, during and
    /// after the move.
    /// </summary>
    internal static class ReportsMembership
    {
        public const string ImplementationNamespace = "Lighthouse.Backend.Services.Implementation.Reports";

        public const string MetricsNamespace = "Lighthouse.Backend.Services.Implementation.Reports.Metrics";

        public const string InterfacesNamespace = "Lighthouse.Backend.Services.Interfaces.Reports";

        private const string KernelOwner = "The shared kernel";

        private const string ApiOwner = "The Reports API, the driving adapter";

        private const string ReturnedThroughTheApi = "The Reports ports return it and the API sends it, so moving it would change the wire format";

        public static IReadOnlyList<string> ModuleRoot { get; } = ["ReportsModule"];

        public static IReadOnlyList<ReportsType> MovingTypes { get; } =
        [
            .. File(ImplementationNamespace, ReportsLayer.Domain, "NewReportFactory.cs", "NewReportFactory"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportCapPolicy.cs", "ReportCapPolicy"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportCreation.cs", "ReportCreation"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "AskedSection.cs", "AskedSection"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "StoredNotesChoice.cs", "StoredNotesChoice"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "StoredReportContent.cs", "StoredReportContent"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "OfferedSection.cs", "OfferedSection"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportLayout.cs", "ReportLayout"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportLayoutChoice.cs", "ReportLayoutChoice"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportNotesChoice.cs", "ReportNotesChoice", "ReportNotesChoiceWords"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportSection.cs", "ReportSection"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportSections.cs", "ReportSections"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportSeriesReading.cs", "ReportSeriesReading"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportWindowPolicy.cs", "ReportWindowPolicy"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "AskedMetricsReport.cs", "AskedMetricsReport"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "AskedMetricsSection.cs", "AskedMetricsSection"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "MetricsReportChartSettings.cs", "MetricsReportChartSettings"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "MetricsReportList.cs", "MetricsReportList"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "MetricsReportContent.cs", "MetricsReportContent"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "MetricsReportPayload.cs", "MetricsReportPayload"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "MetricsReportRange.cs", "MetricsReportRange"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "MetricsReportSection.cs", "MetricsReportSection"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "MetricsReportSections.cs", "MetricsReportSections"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportChartCatalog.cs", "ReportChartCatalog"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "MetricsReportTemplate.cs", "MetricsReportTemplate"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportChartSettingsDetails.cs", "MetricsReportChartSettingsDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportChartSettingsInput.cs", "MetricsReportChartSettingsInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportListDetails.cs", "MetricsReportListDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportListInput.cs", "MetricsReportListInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportDetails.cs", "MetricsReportDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportEditInput.cs", "MetricsReportEditInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportInput.cs", "MetricsReportInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportSectionDetails.cs", "MetricsReportSectionDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportSectionEditInput.cs", "MetricsReportSectionEditInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "MetricsReportSectionInput.cs", "MetricsReportSectionInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportTemplateChartDetails.cs", "ReportTemplateChartDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportChartsByRoleDetails.cs", "ReportChartsByRoleDetails"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "UpperUnitReportMetricSeries.cs", "UpperUnitReportMetricSeries"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportBulkCommands.cs", "ReportBulkCommands"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportBulkRemover.cs", "ReportBulkRemover"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportCommands.cs", "ReportCommands"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportMetricSeriesByOwner.cs", "ReportMetricSeriesByOwner"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportNoteCaller.cs", "ReportNoteCaller"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportNoteCommands.cs", "ReportNoteCommands"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportNoteQueries.cs", "ReportNoteQueries"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportNoteRead.cs", "ReportNoteRead"),
            .. File("Lighthouse.Backend.Models.Reports", ReportsLayer.Domain, "ReportOwnerGoneException.cs", "ReportOwnerGoneException"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportOwnerLookup.cs", "ReportOwnerLookup"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReportQueries.cs", "ReportQueries"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "LeafUnitReportMetricSeries.cs", "LeafUnitReportMetricSeries"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ThenAndNowTemplate.cs", "ThenAndNowTemplate"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "ArrivalsReportMetric.cs", "ArrivalsReportMetric"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "CycleTimeReportMetric.cs", "CycleTimeReportMetric"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "DailySeriesSummary.cs", "DailySeriesSummary"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "ReportMetricCatalog.cs", "ReportMetricCatalog"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "ThroughputReportMetric.cs", "ThroughputReportMetric"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "WindowedReportMetric.cs", "WindowedReportMetric"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "WipReportMetric.cs", "WipReportMetric"),
            .. File(MetricsNamespace, ReportsLayer.ApplicationMetrics, "WorkItemAgeReportMetric.cs", "WorkItemAgeReportMetric"),
            .. File("Lighthouse.Backend.Services.Implementation.Repositories", ReportsLayer.AdaptersPersistence, "ReportRepository.cs", "ReportRepository"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportSectionDetails.cs", "ReportSectionDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportMetricSettingsDetails.cs", "ReportMetricSettingsDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportSectionInput.cs", "ReportSectionInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportMetricSettingsInput.cs", "ReportMetricSettingsInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "DeleteReportPayload.cs", "DeleteReportPayload"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "NewReportInput.cs", "NewReportInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "NewThenAndNowInput.cs", "NewThenAndNowInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportChangeFields.cs", "ReportChangeFields"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportEditInput.cs", "ReportEditInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportEditThenAndNowInput.cs", "ReportEditThenAndNowInput"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportTemplateDetails.cs", "ReportTemplateDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportTemplateMetricDetails.cs", "ReportTemplateMetricDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportTemplatesDetails.cs", "ReportTemplatesDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "UnitReportTemplatesField.cs", "UnitReportTemplatesField"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportSummaryType.cs", "ReportSummaryType"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "UnitReports.cs", "UnitReports"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "UnitReportsField.cs", "UnitReportsField"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportCreationType.cs", "ReportCreationType"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportDetails.cs", "ReportDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportNoteChangeFields.cs", "ReportNoteChangeFields"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportNoteDetails.cs", "ReportNoteDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportNotePayload.cs", "ReportNotePayload"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportNotesField.cs", "ReportNotesField"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportNotesInPdf.cs", "ReportNotesInPdf"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "ReportNoteCallers.cs", "ReportNoteCallers"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportMetricDetails.cs", "ReportMetricDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportNumber.cs", "ReportNumber"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportPayload.cs", "ReportPayload"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportRefusal.cs", "ReportRefusal"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportRefusalReason.cs", "ReportRefusalReason"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportRefusalReasons.cs", "ReportRefusalReasons"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportWindowDetails.cs", "ReportWindowDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ThenAndNowDetails.cs", "ThenAndNowDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "UnitReportCreationField.cs", "UnitReportCreationField"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "UnitReportField.cs", "UnitReportField"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "BulkCreationOutcomeDetails.cs", "BulkCreationOutcomeDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "BulkCreationPayload.cs", "BulkCreationPayload"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "BulkRemovalOutcomeDetails.cs", "BulkRemovalOutcomeDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "BulkRemovalPayload.cs", "BulkRemovalPayload"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "BulkReportChangeFields.cs", "BulkReportChangeFields"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportCreationOptionsDetails.cs", "ReportCreationOptionsDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportCreationTemplateDetails.cs", "ReportCreationTemplateDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportCreationUnitDetails.cs", "ReportCreationUnitDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportMetricKeysDetails.cs", "ReportMetricKeysDetails"),
            .. File(ImplementationNamespace, ReportsLayer.AdaptersGraphQl, "ReportsAcrossUnitsFields.cs", "ReportsAcrossUnitsFields"),
            .. PortFile("IReportBulkCommands.cs", "IReportBulkCommands"),
            .. PortFile("IReportBulkRemover.cs", "IReportBulkRemover"),
            .. PortFile("IReportCallerRights.cs", "IReportCallerRights"),
            .. PortFile("IReportNoteCallerSource.cs", "IReportNoteCallerSource"),
            .. PortFile("IReportOwnerReadAccess.cs", "IReportOwnerReadAccess"),
            .. File(ImplementationNamespace, ReportsLayer.Application, "ReadableReportOwners.cs", "ReadableReportOwners"),
            .. File(ImplementationNamespace, ReportsLayer.Domain, "CallerReadsInTurn.cs", "CallerReadsInTurn"),
            .. PortFile("IReportCommands.cs", "IReportCommands", "ReportEdit"),
            .. PortFile("IReportMetric.cs", "IReportMetric"),
            .. PortFile("IReportMetricSeries.cs", "IReportMetricSeries", "CycleTimePercentiles"),
            .. PortFile("IReportNoteCommands.cs", "IReportNoteCommands"),
            .. PortFile("IReportNoteQueries.cs", "IReportNoteQueries"),
            .. PortFile("IReportNoteStore.cs", "IReportNoteStore"),
            .. PortFile("IReportOwnerLookup.cs", "IReportOwnerLookup", "ReportOwnerFacts", "ReportOwnerRow"),
            .. PortFile("IReportOwnerWriteAccess.cs", "IReportOwnerWriteAccess"),
            .. PortFile("IReportQueries.cs", "IReportQueries"),
            .. PortFile("IReportReader.cs", "IReportReader"),
            .. PortFile("IReportTemplate.cs", "IReportTemplate", "ReportCalendar"),
            .. PortFile("IReportWriter.cs", "IReportWriter"),
        ];

        public static IReadOnlyList<ReportsTypeThatStays> TypesThatStay { get; } =
        [
            new("Report", "Lighthouse.Backend.Models.Reports", KernelOwner, "The database context stores it as the reports table, so moving it would change the stored model"),
            new("ThenAndNowPayload", "Lighthouse.Backend.Models.Reports", KernelOwner, "It is the payload stored with each report, so moving it would change what is stored"),
            .. Stays(KernelOwner, "Lighthouse.Backend.Models.Reports", "The stored report and its payload are built from it, so it stays beside them",
                "ReportOwner",
                "ReportOwnerKind",
                "ReportWindow",
                "CapturedValue"),
            .. Stays(KernelOwner, "Lighthouse.Backend.Models.Reports", ReturnedThroughTheApi,
                "ReportOutcomeStatus",
                "ReportOutcome`1",
                "NewReport",
                "NewThenAndNow",
                "ReportTemplatesRead",
                "ReportTemplateRead",
                "ReportTemplateMetricRead",
                "ReportList",
                "ReportsAcrossOwners",
                "ReportCreationOptions",
                "ReportCreationTemplate",
                "ReportCreationOwner",
                "ReportSummary",
                "ThenAndNowSummary",
                "ReportRead",
                "ThenAndNowRead",
                "MetricRead",
                "ReportBulkRun",
                "ReportCreationStatus",
                "ReportOwnerOutcome",
                "ReportBulkCreation",
                "ReportRemovalStatus",
                "ReportRemovalOutcome",
                "ReportBulkRemoval",
                "ReportRefusalCodes"),
            new("ReportNote", "Lighthouse.Backend.Models.Reports", KernelOwner, "The database context stores it as the report notes table, so moving it would change the stored model"),
            .. Stays(ApiOwner, "Lighthouse.Backend.API", "A controller is the module's driving adapter and stays with the other controllers",
                "TeamReportsController",
                "PortfolioReportsController",
                "ReportsController",
                "ReportsControllerBase"),
            new("ReportOwnerWriteAccess", "Lighthouse.Backend.API", ApiOwner,
                "It answers the owner-write port from the caller's permissions, which only the API holds, so it is built in the API"),
            .. Stays(ApiOwner, "Lighthouse.Backend.API.DTO.Reports", "A request is the wire shape of the driving adapter and stays with the other ones",
                "NewReportRequest",
                "NewThenAndNowRequest",
                "NewReportsForOwnersRequest",
                "ReportOwnerRequest",
                "ReportEditRequest",
                "ReportEditThenAndNowRequest",
                "ReportRemovalRequest",
                "ReportNoteDto",
                "ReportNoteRequest"),
        ];

        public static IReadOnlyList<ReportsTarget> TargetsNamingAMovingType { get; } = [];

        private static IEnumerable<ReportsType> File(string oldNamespace, ReportsLayer layer, string file, params string[] names)
            => names.Select(name => new ReportsType(name, layer, oldNamespace, file, InAPortFile: false));

        private static IEnumerable<ReportsType> PortFile(string file, params string[] names)
            => names.Select(name => new ReportsType(name, ReportsLayer.Application, InterfacesNamespace, file, InAPortFile: true));

        private static IEnumerable<ReportsTypeThatStays> Stays(string owner, string inNamespace, string reason, params string[] names)
            => names.Select(name => new ReportsTypeThatStays(name, inNamespace, owner, reason));
    }
}
