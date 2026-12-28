using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The closed items the points of the comparison stand for.</summary>
    [ExtendObjectType("EstimateAgainstCycleTime")]
    public class EstimateItemsFields
    {
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<FlowItem> GetItems([Parent] EstimateAgainstCycleTimeAnswer comparison, MeasuredUnits units, ItemListReader itemList)
        {
            var named = comparison.DataPoints.SelectMany(point => point.WorkItemIds).ToHashSet();
            var range = comparison.Range;

            return [.. itemList.Closed(range.UnitAmong(units), range.Start, range.End).Select(closed => closed.Row).Where(row => named.Contains(row.Id))];
        }
    }
}
