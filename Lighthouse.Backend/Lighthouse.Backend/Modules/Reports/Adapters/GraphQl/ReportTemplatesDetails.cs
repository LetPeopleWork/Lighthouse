using HotChocolate;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplates")]
    public sealed record ReportTemplatesDetails(DateOnly Today, DateOnly? EarliestStart, int MinimumLengthDays, IReadOnlyList<ReportTemplateDetails> Templates)
    {
        public static ReportTemplatesDetails Of(ReportTemplatesRead read)
            => new(read.Today, read.EarliestStart, read.MinimumLengthDays, [.. read.Templates.Select(template
                => new ReportTemplateDetails(template.TemplateKey, [.. template.Metrics.Select(metric => new ReportTemplateMetricDetails(metric.Key))]))]);
    }
}
