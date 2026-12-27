using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One section of a report with what is set inside it.</summary>
    [GraphQLName("ReportSection")]
    public sealed record ReportSectionDetails(string Id, ReportMetricSettingsDetails? MetricSettings)
    {
        public static ReportSectionDetails Of(ReportSection section)
            => new(section.Id, new ReportMetricSettingsDetails(section.Numbers));
    }
}
