using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>How likely each item in progress of a leaf unit is to miss its service level expectation.</summary>
    public interface ISleRisk
    {
        IEnumerable<SleRiskDto> Of(Team leafUnit);
    }
}
