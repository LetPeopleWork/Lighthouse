using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public interface ILeafUnitCreatedItems
    {
        /// <summary>The items of the given types created on each day.</summary>
        RunChartData Of(Team leafUnit, IEnumerable<string> workItemTypes, DateTime startDate, DateTime endDate);
    }
}
