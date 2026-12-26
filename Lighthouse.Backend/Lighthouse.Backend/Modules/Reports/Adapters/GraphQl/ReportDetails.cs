using HotChocolate;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("Report")]
    public sealed record ReportDetails(
        int Id,
        string Name,
        string TemplateKey,
        DateOnly CreatedOn,
        Guid ConcurrencyToken,
        IReadOnlyList<string> ShownMetricKeys,
        ThenAndNowDetails? ThenAndNow,
        [property: GraphQLIgnore] UnitId Unit)
    {
        public static ReportDetails Of(ReportRead read, UnitId unit)
            => new(
                read.Id,
                read.Name,
                read.TemplateKey,
                read.CreatedOn,
                read.ConcurrencyToken,
                read.ShownMetricKeys,
                read.ThenAndNow is { } thenAndNow ? ThenAndNowDetails.Of(thenAndNow) : null,
                unit);
    }
}
