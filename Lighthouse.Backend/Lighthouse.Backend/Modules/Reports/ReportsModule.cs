using HotChocolate.Execution.Configuration;
using Lighthouse.Backend.Modules.Reports.Adapters.GraphQl;
using Lighthouse.Backend.Modules.Reports.Adapters.Persistence;
using Lighthouse.Backend.Modules.Reports.Application.Metrics;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports
{
    public static class ReportsModule
    {
        public static IServiceCollection AddReports(this IServiceCollection serviceCollection)
        {
            serviceCollection.AddScoped<ReportRepository>();
            serviceCollection.AddScoped<IReportReader>(provider => provider.GetRequiredService<ReportRepository>());
            serviceCollection.AddScoped<IReportWriter>(provider => provider.GetRequiredService<ReportRepository>());
            serviceCollection.AddScoped<IReportNoteStore>(provider => provider.GetRequiredService<ReportRepository>());
            serviceCollection.AddScoped<IReportNoteQueries, ReportNoteQueries>();
            serviceCollection.AddScoped<IReportNoteCommands, ReportNoteCommands>();
            serviceCollection.AddScoped<IReportOwnerLookup, ReportOwnerLookup>();
            serviceCollection.AddScoped<LeafUnitReportMetricSeries>();
            serviceCollection.AddScoped<UpperUnitReportMetricSeries>();
            serviceCollection.AddScoped<IReportMetricSeries, ReportMetricSeriesByOwner>();
            serviceCollection.AddScoped<IReportMetric, CycleTimeReportMetric>();
            serviceCollection.AddScoped<IReportMetric, ThroughputReportMetric>();
            serviceCollection.AddScoped<IReportMetric, WipReportMetric>();
            serviceCollection.AddScoped<IReportMetric, WorkItemAgeReportMetric>();
            serviceCollection.AddScoped<IReportMetric, ArrivalsReportMetric>();
            serviceCollection.AddScoped<ReportMetricCatalog>();
            serviceCollection.AddScoped<IReportTemplate, ThenAndNowTemplate>();
            serviceCollection.AddScoped<IReportTemplate, MetricsReportTemplate>();
            serviceCollection.AddScoped<IReportQueries, ReportQueries>();
            serviceCollection.AddScoped<IReportCommands, ReportCommands>();
            serviceCollection.AddScoped<IReportBulkCommands, ReportBulkCommands>();
            serviceCollection.AddScoped<IReportBulkRemover, ReportBulkRemover>();

            return serviceCollection;
        }

        // Who asks is read from the request, which only the host can do, so it hands in how.
        public static IServiceCollection AddReportCallerRights<TRights, TNoteCallers>(this IServiceCollection serviceCollection)
            where TRights : class, IReportCallerRights
            where TNoteCallers : class, IReportNoteCallerSource
            => serviceCollection
                .AddScoped<CallerReadsInTurn>()
                .AddScoped<IReportCallerRights, TRights>()
                .AddScoped<IReportNoteCallerSource, TNoteCallers>();

        public static IRequestExecutorBuilder AddReportsToSchema(this IRequestExecutorBuilder schema)
            => schema
                .AddTypeExtension<ReportsAcrossUnitsFields>()
                .AddTypeExtension<BulkReportChangeFields>()
                .AddTypeExtension<UnitReportsField>()
                .AddTypeExtension<UnitReportField>()
                .AddTypeExtension<UnitReportCreationField>()
                .AddTypeExtension<UnitReportTemplatesField>()
                .AddTypeExtension<ReportChangeFields>()
                .AddTypeExtension<ReportNotesField>()
                .AddTypeExtension<ReportNoteChangeFields>()
                .AddInputObjectType<NewReportInput>(input => input.Name("NewReport"))
                .AddInputObjectType<NewThenAndNowInput>(input => input.Name("NewThenAndNow"))
                .AddInputObjectType<ReportEditInput>(input => input.Name("ReportEdit"))
                .AddInputObjectType<ReportEditThenAndNowInput>(input => input.Name("ReportEditThenAndNow"))
                .AddType<ReportSummaryType>()
                .AddType<ReportCreationType>();
    }
}
