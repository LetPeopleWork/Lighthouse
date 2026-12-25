using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The throughput of a unit on any level. Only a leaf unit has a throughput filter, so only a leaf unit can be
    /// asked with a filter mode; asked without one, every item counts.
    /// </summary>
    public interface IUnitThroughput
    {
        Throughput Of(Unit unit, DateTime startDate, DateTime endDate);

        Throughput Of(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode);

        /// <summary>
        /// The throughput with the filter as it is set at this moment, for a caller that remembers what it builds from it.
        /// </summary>
        Throughput FilteredNow(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode);

        Throughput WithoutBlackoutDays(Unit unit, DateTime startDate, DateTime endDate);

        Throughput WithoutBlackoutDays(Team leafUnit, DateTime startDate, DateTime endDate, ThroughputFilterMode mode);
    }
}
