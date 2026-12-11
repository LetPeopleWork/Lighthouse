using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.TestDoubles
{
    public sealed class ThroughputFilterThatKeepsEverything : IThroughputFilter
    {
        public FilteredThroughput Filter(Throughput throughput, Team team, ThroughputFilterMode mode) => new(throughput, false, null);
    }
}
