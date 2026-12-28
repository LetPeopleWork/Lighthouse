using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What a unit had in progress on a day.</summary>
    [ExtendObjectType("FlowMetricsOnDay")]
    public class ItemsInProgressFields
    {
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<FlowItem> GetItemsInProgress([Parent] FlowMetricsOfDay day, MeasuredUnits units, ItemListReader itemList)
            => [.. itemList.InProgressOn(day.UnitAmong(units), day.Start).Select(inProgress => inProgress.Row)];

        [Cost(10)]
        [SafeToCompress]
        public int GetTotalWorkItemAge([Parent] FlowMetricsOfDay day, MeasuredUnits units, IUnitMetrics metrics)
            => metrics.TotalWorkItemAge(day.UnitAmong(units).Unit, day.Start);

        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<PercentileAnswer> GetWorkItemAgePercentiles([Parent] FlowMetricsOfDay day, MeasuredUnits units, IUnitMetrics metrics)
            => PercentileAnswer.AllOf(metrics.WorkItemAgePercentiles(day.UnitAmong(units).Unit, day.Start));
    }
}
