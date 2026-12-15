using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface IOverTimeHistory
    {
        OverTimeAnswer<IReadOnlyList<PercentilesOverTimeSnapshot>> Percentiles(UnitId unit, MetricType metricType, int? horizon, DateTime? start, DateTime? end);

        OverTimeAnswer<IReadOnlyList<ProcessBehaviorSnapshot>> ProcessBehavior(UnitId unit, ProcessBehaviorMetricType type, DateTime? start, DateTime? end);

        OverTimeAnswer<WithinSleOverTimeDto> WithinSle(UnitId unit, int horizon, DateTime? start, DateTime? end);
    }
}
