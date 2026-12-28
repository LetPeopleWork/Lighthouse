using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    public sealed record TimeInState(string State, IReadOnlyList<TimeOfItemInState> Items)
    {
        /// <summary>In the order of the times. An item that is gone since the times were worked out is left out.</summary>
        public static TimeInState Of(CumulativeStateTimeItemsDto time, IReadOnlyDictionary<int, FlowItem> rows) => new(
            time.State,
            [.. time.Items.Where(item => rows.ContainsKey(item.WorkItemId)).Select(item => new TimeOfItemInState(rows[item.WorkItemId], item.DaysContributed))]);
    }
}
