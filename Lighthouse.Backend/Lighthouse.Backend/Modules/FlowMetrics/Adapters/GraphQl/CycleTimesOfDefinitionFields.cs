using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What there is to say about one Cycle Time. Each answer is worked out only when it is asked for.</summary>
    [ExtendObjectType("CycleTimes")]
    public class CycleTimesOfDefinitionFields
    {
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<FlowItem> GetItems([Parent] CycleTimesOfDefinition times, MeasuredUnits units, ItemListReader itemList)
            => [.. itemList.Closed(times.Range.UnitAmong(units), times.Range.Start, times.Range.End, times.DefinitionId).Select(closed => closed.Row)];

        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<PercentileAnswer> GetPercentiles([Parent] CycleTimesOfDefinition times, MeasuredUnits units, IUnitMetrics metrics)
        {
            var (unit, range) = (times.Range.UnitAmong(units).Unit, times.Range);

            return PercentileAnswer.AllOf(times.DefinitionId is { } definition
                ? metrics.NamedCycleTimePercentiles(unit, range.Start, range.End, definition)
                : metrics.CycleTimePercentiles(unit, range.Start, range.End));
        }

        [Cost(10)]
        [SafeToCompress]
        public PercentileComparison GetComparison([Parent] CycleTimesOfDefinition times, MeasuredUnits units, IUnitMetrics metrics)
            => PercentileComparison.Of(metrics.CycleTimePercentilesComparison(times.Range.UnitAmong(units).Unit, times.Range.Start, times.Range.End, times.DefinitionId));

        [Cost(10)]
        [SafeToCompress]
        public CycleTimeOutliers GetOutliers([Parent] CycleTimesOfDefinition times, MeasuredUnits units, IUnitMetrics metrics)
            => CycleTimeOutliers.Of(metrics.CycleTimeOutliers(times.Range.UnitAmong(units).Unit, times.Range.Start, times.Range.End, times.DefinitionId));
    }
}
