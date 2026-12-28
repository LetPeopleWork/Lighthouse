using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>The percentiles recorded on one day.</summary>
    public sealed record PercentilesOfDay(DateOnly RecordedAt, int P50, int P70, int P85, int P95)
    {
        public static PercentilesOfDay Of(PercentilesOverTimeSnapshot snapshot)
            => new(snapshot.RecordedAt, snapshot.P50, snapshot.P70, snapshot.P85, snapshot.P95);
    }
}
