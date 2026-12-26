using Lighthouse.Backend.Models.Reports;
using Lighthouse.Backend.Modules.Reports.Application;
using Lighthouse.Backend.Modules.Reports.Domain;

namespace Lighthouse.Backend.Modules.Reports.Application.Metrics
{
    /// <summary>
    /// The Metrics tab's cycle-time percentiles over a window: the 95th, 85th, 70th and 50th. Each rests on the finished
    /// items with a cycle time in its window, and none is shown when nothing finished.
    /// </summary>
    public class CycleTimeReportMetric(IReportMetricSeries series) : WindowedReportMetric(series)
    {
        public const string MetricKey = "cycle-time";

        public const string NoFinishedItems = "no-finished-items";

        private const string P95 = "p95";
        private const string P85 = "p85";
        private const string P70 = "p70";
        private const string P50 = "p50";

        public override string Key => MetricKey;

        public override OfferedSection Offered { get; } = new(MetricKey, [P95, P85, P70, P50], [P85, P50]);

        protected override Dictionary<string, CapturedValue> ValuesOver(ReportOwner owner, ReportWindow window)
        {
            var percentiles = Series.CycleTimePercentiles(owner, window);

            return new()
            {
                [P95] = ValueOf(percentiles.P95, percentiles.FinishedItems),
                [P85] = ValueOf(percentiles.P85, percentiles.FinishedItems),
                [P70] = ValueOf(percentiles.P70, percentiles.FinishedItems),
                [P50] = ValueOf(percentiles.P50, percentiles.FinishedItems),
            };
        }

        private static CapturedValue ValueOf(int percentile, int finishedItems)
            => finishedItems > 0 ? CapturedValue.Shown(percentile, finishedItems) : CapturedValue.Absent(NoFinishedItems);
    }
}
