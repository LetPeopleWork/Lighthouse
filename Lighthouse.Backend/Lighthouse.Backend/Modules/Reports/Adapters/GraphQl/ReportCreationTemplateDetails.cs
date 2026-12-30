using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportCreationTemplate")]
    public sealed record ReportCreationTemplateDetails(string TemplateKey, ReportMetricKeysDetails MetricKeys, IReadOnlyList<ReportTemplateMetricDetails> Metrics, ReportChartsByRoleDetails Charts);
}
