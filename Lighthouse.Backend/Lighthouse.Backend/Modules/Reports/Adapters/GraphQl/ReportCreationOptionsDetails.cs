using HotChocolate;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportCreationOptions")]
    public sealed record ReportCreationOptionsDetails(DateOnly Today, int MinimumLengthDays, IReadOnlyList<ReportCreationTemplateDetails> Templates, IReadOnlyList<ReportCreationUnitDetails> Units)
    {
        public static ReportCreationOptionsDetails Of(ReportCreationOptions options)
            => new(
                options.Today,
                options.MinimumLengthDays,
                [.. options.Templates.Select(template => new ReportCreationTemplateDetails(
                    template.TemplateKey,
                    new ReportMetricKeysDetails(template.MetricKeysByOwnerKind[ReportOwnerKind.Team], template.MetricKeysByOwnerKind[ReportOwnerKind.Portfolio])))],
                [.. options.Owners.Select(owner => new ReportCreationUnitDetails(owner.OwnerLevel, owner.OwnerId, owner.OwnerName, owner.EarliestStart))]);
    }
}
