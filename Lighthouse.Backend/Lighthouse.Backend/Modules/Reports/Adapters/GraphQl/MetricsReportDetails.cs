using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    /// <summary>The days a metrics report covers on the day it is read, both ends included, and its charts in their order.</summary>
    [GraphQLName("MetricsReport")]
    public sealed record MetricsReportDetails(int DaysBack, DateOnly From, DateOnly To, IReadOnlyList<MetricsReportSectionDetails> Sections)
    {
        public static MetricsReportDetails Of(MetricsReportContent content)
            => new(content.DaysBack, content.From, content.To, [.. content.Sections.Select(MetricsReportSectionDetails.Of)]);
    }
}
