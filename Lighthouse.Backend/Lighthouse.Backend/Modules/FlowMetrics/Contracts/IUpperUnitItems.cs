using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>The lists of the Features themselves that other classes ask of an upper unit.</summary>
    public interface IUpperUnitItems
    {
        IEnumerable<Feature> ClosedBetween(Portfolio upperUnit, DateTime startDate, DateTime endDate);

        IReadOnlyList<Feature> ToDoOrInProgress(Portfolio upperUnit);

        /// <summary>The upper unit's items with these ids.</summary>
        IReadOnlyList<Feature> Numbered(Portfolio upperUnit, IReadOnlyCollection<int> ids);

        IEnumerable<Feature> InProgressOn(Portfolio upperUnit, DateTime day);

        /// <summary>The state each item held on the day, keyed by the item's id.</summary>
        IReadOnlyDictionary<int, StateAsOf> StatesOn(DateTime asOf, Portfolio upperUnit, IReadOnlyCollection<Feature> items);

        IReadOnlyList<CycleTimeFeature> CycleTimeData(Portfolio upperUnit, DateTime startDate, DateTime endDate, int? definitionId = null);
    }
}
