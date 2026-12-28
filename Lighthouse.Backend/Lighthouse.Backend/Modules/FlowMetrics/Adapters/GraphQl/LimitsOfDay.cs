using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The natural process limits and the average recorded on one day.</summary>
    public sealed record LimitsOfDay(DateOnly RecordedAt, int Unpl, int Average, int Lnpl)
    {
        public static LimitsOfDay Of(ProcessBehaviorSnapshot snapshot)
            => new(snapshot.RecordedAt, snapshot.Unpl, snapshot.Average, snapshot.Lnpl);
    }
}
