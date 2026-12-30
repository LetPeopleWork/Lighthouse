using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplateChart")]
    public sealed record ReportTemplateChartDetails(string Key, IReadOnlyList<string> Settings, IReadOnlyList<string> Columns)
    {
        public static IReadOnlyList<ReportTemplateChartDetails> On(LevelRole role, IReadOnlyList<string> chartKeys)
            => [.. chartKeys.Select(chart => new ReportTemplateChartDetails(chart, ReportChartCatalog.SettingsOf(chart), ReportChartCatalog.ColumnsOf(chart, role)))];
    }
}
