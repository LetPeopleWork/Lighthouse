using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>What was blocked for a unit on a day.</summary>
    [ExtendObjectType("FlowMetricsOnDay")]
    public class BlockedItemsFields
    {
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<FlowItem> GetBlockedItems([Parent] FlowMetricsOfDay day, MeasuredUnits units, ItemListReader itemList)
            => itemList.BlockedOn(day.UnitAmong(units), day.Day);
    }
}
