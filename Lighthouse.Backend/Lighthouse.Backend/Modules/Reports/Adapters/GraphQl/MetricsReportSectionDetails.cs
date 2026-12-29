using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("MetricsReportSection")]
    public sealed record MetricsReportSectionDetails(string Id, string Chart)
    {
        public static MetricsReportSectionDetails Of(MetricsReportSection section) => new(section.Id, section.Chart);
    }
}
