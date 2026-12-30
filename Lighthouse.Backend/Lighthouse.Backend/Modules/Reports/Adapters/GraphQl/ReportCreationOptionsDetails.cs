using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportCreationOptions")]
    public sealed record ReportCreationOptionsDetails(DateOnly Today, int MinimumLengthDays, IReadOnlyList<ReportCreationTemplateDetails> Templates, IReadOnlyList<ReportCreationUnitDetails> Units)
    {
        public static ReportCreationOptionsDetails Of(ReportCreationOptions options, Func<string, IReadOnlyList<OfferedSection>> offeredBy, Func<string, LevelRole, IReadOnlyList<string>> chartKeysOf)
            => new(
                options.Today,
                options.MinimumLengthDays,
                [.. options.Templates.Select(template => new ReportCreationTemplateDetails(
                    template.TemplateKey,
                    new ReportMetricKeysDetails(template.MetricKeysByOwnerKind[ReportOwnerKind.Team], template.MetricKeysByOwnerKind[ReportOwnerKind.Portfolio]),
                    [.. offeredBy(template.TemplateKey).Select(ReportTemplateMetricDetails.Of)],
                    ReportChartsByRoleDetails.Of(role => chartKeysOf(template.TemplateKey, role))))],
                [.. options.Owners.Select(owner => new ReportCreationUnitDetails(owner.OwnerLevel, owner.OwnerId, owner.OwnerName, owner.EarliestStart))]);
    }
}
