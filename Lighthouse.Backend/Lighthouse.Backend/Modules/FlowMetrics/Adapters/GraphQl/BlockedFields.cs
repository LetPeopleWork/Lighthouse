using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>How many items of a unit were blocked on each day up to the end of the range.</summary>
    [ExtendObjectType("FlowMetrics")]
    public class BlockedFields
    {
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<BlockedCountOfDay> GetBlockedCounts([Parent] FlowMetricsOfRange range, MeasuredUnits units, IBlockedHistoryQuery blockedHistory)
        {
            var unit = UnitId.Of(range.UnitAmong(units).Unit);
            var counted = blockedHistory.CountHistory(unit, DateOnly.FromDateTime(range.Start), DateOnly.FromDateTime(range.End));

            return [.. counted.Select(point => new BlockedCountOfDay(point.Day, point.BlockedCount))];
        }
    }
}
