using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplateMetric")]
    public sealed record ReportTemplateMetricDetails(string Key);
}
