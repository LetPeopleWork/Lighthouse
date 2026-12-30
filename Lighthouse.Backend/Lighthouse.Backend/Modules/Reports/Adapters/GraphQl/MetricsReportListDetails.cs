using HotChocolate;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("MetricsReportList")]
    public sealed record MetricsReportListDetails(IReadOnlyList<string> Columns, string OrderBy, bool Descending, int? First)
    {
        public static MetricsReportListDetails? Of(MetricsReportList? list) => list is null ? null : new(list.Columns, list.OrderBy, list.Descending, list.First);
    }
}
