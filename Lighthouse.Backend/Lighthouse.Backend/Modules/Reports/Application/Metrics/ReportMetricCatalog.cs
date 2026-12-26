using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Reports.Application;

namespace Lighthouse.Backend.Modules.Reports.Application.Metrics
{
    /// <summary>Every metric this version can put in a report, in the order a report shows them.</summary>
    public class ReportMetricCatalog(IEnumerable<IReportMetric> metrics)
    {
        private readonly List<IReportMetric> metrics = [.. metrics];

        public IReadOnlyList<IReportMetric> All => metrics;

        public IReadOnlyList<IReportMetric> For(LevelRole ownerRole) => [.. metrics.Where(metric => metric.AppliesTo(ownerRole))];

        public IReportMetric? Find(string key) => metrics.Find(metric => metric.Key == key);
    }
}
