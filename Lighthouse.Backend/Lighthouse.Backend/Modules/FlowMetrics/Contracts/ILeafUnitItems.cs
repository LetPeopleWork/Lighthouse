using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>The lists of the Work Items themselves that other classes ask of a leaf unit.</summary>
    public interface ILeafUnitItems
    {
        IEnumerable<WorkItem> ClosedBetween(Team leafUnit, DateTime startDate, DateTime endDate);

        IReadOnlyList<WorkItem> ToDoOrInProgress(Team leafUnit);

        /// <summary>The leaf unit's items with these ids, without their state changes.</summary>
        IReadOnlyList<WorkItem> Numbered(Team leafUnit, IReadOnlyCollection<int> ids);

        /// <summary>The items in progress on the day, each in the state it was in then.</summary>
        IEnumerable<WorkItem> InProgressOn(Team leafUnit, DateTime day);

        IReadOnlyList<CycleTimeWorkItem> CycleTimeData(Team leafUnit, DateTime startDate, DateTime endDate, int? definitionId = null);
    }
}
