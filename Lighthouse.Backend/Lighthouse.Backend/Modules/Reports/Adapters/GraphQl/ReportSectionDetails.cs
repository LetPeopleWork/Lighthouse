using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>One section of a report, without settings when it offers no choice.</summary>
    [GraphQLName("ReportSection")]
    public sealed record ReportSectionDetails(string Id, ReportMetricSettingsDetails? MetricSettings)
    {
        public static ReportSectionDetails Of(ReportSection section)
            => new(section.Id, section.Numbers.Count > 0 ? new ReportMetricSettingsDetails(section.Numbers) : null);
    }
}
