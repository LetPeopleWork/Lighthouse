using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("MetricsReportSection")]
    public sealed record MetricsReportSectionDetails(string Id, string Chart, string? Title, MetricsReportChartSettingsDetails? Settings, bool ShowChart, MetricsReportListDetails? List)
    {
        public static MetricsReportSectionDetails Of(MetricsReportSection section) => new(section.Id, section.Chart, section.Title, MetricsReportChartSettingsDetails.Of(section.Settings), section.ShowChart, MetricsReportListDetails.Of(section.List));
    }
}
