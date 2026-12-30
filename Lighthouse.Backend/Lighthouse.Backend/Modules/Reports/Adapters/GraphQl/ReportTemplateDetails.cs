using HotChocolate;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplate")]
    public sealed record ReportTemplateDetails(string TemplateKey, IReadOnlyList<ReportTemplateMetricDetails> Metrics, [property: GraphQLIgnore] Lazy<IReadOnlyList<string>> ChartKeys, [property: GraphQLIgnore] LevelRole OwnerRole)
    {
        /// <summary>The charts a report of this type can hold on the unit's level; none for a type that holds no charts.</summary>
        public IReadOnlyList<ReportTemplateChartDetails> GetCharts() => ReportTemplateChartDetails.On(OwnerRole, ChartKeys.Value);
    }
}
