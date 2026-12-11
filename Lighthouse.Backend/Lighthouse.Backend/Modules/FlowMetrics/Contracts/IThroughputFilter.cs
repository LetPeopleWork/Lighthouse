using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>
    /// Which of a Team's finished work items count towards the throughput a forecast is built from.
    /// </summary>
    public interface IThroughputFilter
    {
        FilteredThroughput Filter(Throughput throughput, Team team, ThroughputFilterMode mode);
    }
}
