using HotChocolate;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The items that took longer than the limit of the unit's baseline.</summary>
    public sealed record CycleTimeOutliers(
        [property: GraphQLDescription("In days. Null when the baseline gives no limit, and then no item is an outlier.")] double? Limit,
        IReadOnlyList<int> ItemIds)
    {
        public static CycleTimeOutliers Of(OutlierVerdict verdict) => verdict is OutlierVerdict.Limited limited
            ? new CycleTimeOutliers(limited.UpperNaturalProcessLimitDays, limited.OutlierWorkItemIds)
            : new CycleTimeOutliers(null, []);
    }
}
