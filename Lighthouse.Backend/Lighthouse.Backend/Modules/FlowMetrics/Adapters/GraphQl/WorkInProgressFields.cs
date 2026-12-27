using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What a unit had in progress over the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class WorkInProgressFields
    {
        [Cost(10)]
        [SafeToCompress]
        public ItemsPerDay GetWorkInProgress([Parent] FlowMetricsOfRange range, MeasuredUnits units, ItemsPerDayReader itemsPerDay)
            => itemsPerDay.InProgress(range.UnitAmong(units), range.Start, range.End);

        [Cost(10)]
        [SafeToCompress]
        public SnapshotComparison GetWipComparison([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => SnapshotComparison.Of(metrics.WipComparison(range.UnitAmong(units).Unit, range.Start, range.End));

        [Cost(10)]
        [SafeToCompress]
        public SnapshotComparison GetTotalWorkItemAgeComparison([Parent] FlowMetricsOfRange range, MeasuredUnits units, IUnitMetrics metrics)
            => SnapshotComparison.Of(metrics.TotalWorkItemAgeComparison(range.UnitAmong(units).Unit, range.Start, range.End));
    }
}
