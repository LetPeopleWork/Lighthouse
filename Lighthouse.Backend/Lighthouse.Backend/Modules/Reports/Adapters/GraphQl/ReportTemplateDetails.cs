using HotChocolate;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplate")]
    public sealed record ReportTemplateDetails(string TemplateKey, IReadOnlyList<ReportTemplateMetricDetails> Metrics);
}
