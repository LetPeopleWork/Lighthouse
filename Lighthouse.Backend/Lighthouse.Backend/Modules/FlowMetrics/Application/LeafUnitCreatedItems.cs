using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// How many items of the named types a leaf unit created on each day.
    /// </summary>
    public class LeafUnitCreatedItems(
        ILogger<LeafUnitCreatedItems> logger,
        LeafUnitItems items,
        UnitMetricsCaches caches,
        ILighthouseClock clock)
        : ILeafUnitCreatedItems
    {
        private readonly DailyCounts dailyCounts = new(clock);

        public RunChartData Of(Team leafUnit, IEnumerable<string> workItemTypes, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Created Items of type {WorkItemTypes} for Unit {UnitName} between {StartDate} and {EndDate}", string.Join(", ", workItemTypes), leafUnit.Name, startDate.Date, endDate.Date);

            return caches.Of(leafUnit).GetOrCalculate(leafUnit, $"CreatedItems_{string.Join("-", workItemTypes)}_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
                         {
                             var includedWorkItems = workItemTypes.Select(itemTypes => itemTypes.ToLowerInvariant()).ToList();

                             var allItems = items.All(leafUnit);
                             var creationRunChart = dailyCounts.GenerateCreationRunChart(startDate, endDate, allItems.Where(item => includedWorkItems.Contains(item.Type.ToLowerInvariant())));

                             return new RunChartData(creationRunChart);
                         }, logger);
        }
    }
}
