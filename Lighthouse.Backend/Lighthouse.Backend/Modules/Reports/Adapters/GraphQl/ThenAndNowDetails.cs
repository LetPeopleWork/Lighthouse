using HotChocolate;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ThenAndNow")]
    public sealed record ThenAndNowDetails(
        ReportWindowDetails ThenWindow,
        ReportWindowDetails NowWindow,
        bool ThenRebuildable,
        IReadOnlyList<ReportMetricDetails> Metrics)
    {
        public static ThenAndNowDetails Of(ThenAndNowRead read)
            => new(
                ReportWindowDetails.Of(read.ThenWindow),
                ReportWindowDetails.Of(read.NowWindow),
                read.ThenRebuildable,
                [.. read.Metrics.Select(metric => ReportMetricDetails.Of(metric.Key, metric.Value))]);
    }
}
