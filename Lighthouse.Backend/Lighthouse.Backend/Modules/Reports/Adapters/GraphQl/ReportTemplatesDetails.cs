using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportTemplates")]
    public sealed record ReportTemplatesDetails(DateOnly Today, DateOnly? EarliestStart, int MinimumLengthDays, IReadOnlyList<ReportTemplateDetails> Templates)
    {
        public static ReportTemplatesDetails Of(ReportTemplatesRead read, Func<string, IReadOnlyList<OfferedSection>> offeredBy, Func<string, IReadOnlyList<string>> chartsOf, LevelRole ownerRole)
            => new(read.Today, read.EarliestStart, read.MinimumLengthDays, [.. read.Templates.Select(template => TemplateOf(template, offeredBy(template.TemplateKey), new Lazy<IReadOnlyList<string>>(() => chartsOf(template.TemplateKey)), ownerRole))]);

        private static ReportTemplateDetails TemplateOf(ReportTemplateRead template, IReadOnlyList<OfferedSection> offered, Lazy<IReadOnlyList<string>> charts, LevelRole ownerRole)
            => new(template.TemplateKey, [.. template.Metrics.Select(metric => ReportTemplateMetricDetails.Of(
                offered.FirstOrDefault(section => section.Id == metric.Key) ?? new OfferedSection(metric.Key, [], [])))], charts, ownerRole);
    }
}
