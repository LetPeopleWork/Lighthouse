using HotChocolate;
using Lighthouse.Backend.Models.Reports;

namespace Lighthouse.Backend.Modules.Reports.Adapters.GraphQl
{
    [GraphQLName("ReportMetric")]
    public sealed record ReportMetricDetails(string Key, IReadOnlyList<ReportNumber> AtThen, IReadOnlyList<ReportNumber> AtNow)
    {
        public static ReportMetricDetails Of(string key, MetricRead metric)
            => new(key, Numbers(metric.AtThen), Numbers(metric.AtNow));

        private static List<ReportNumber> Numbers(IReadOnlyDictionary<string, CapturedValue> side)
            => [.. side.Select(number => ReportNumber.Of(number.Key, number.Value))];
    }
}
