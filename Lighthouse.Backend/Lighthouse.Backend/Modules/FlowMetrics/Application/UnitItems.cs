using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The items of a unit on any level. The level decides where they are read from, and nothing else asks for it.
    /// </summary>
    public class UnitItems(LeafUnitItems leafUnits, UpperUnitItems upperUnits)
    {
        /// <summary>The done items, each with its state changes.</summary>
        public IReadOnlyList<WorkItem> Done(Unit unit) => OnTheLevelOf(unit,
            leafUnit => leafUnits.WithStateChangesAndStateEntry(leafUnit, leafUnits.Done(leafUnit)),
            upperUnit => upperUnits.WithStateChanges(upperUnits.Done(upperUnit)));

        /// <summary>The items in progress or done, each with its state changes.</summary>
        public IReadOnlyList<WorkItem> InProgressOrDone(Unit unit) => OnTheLevelOf(unit,
            leafUnit => leafUnits.WithStateChangesAndStateEntry(leafUnit, leafUnits.InProgressOrDone(leafUnit)),
            upperUnit => upperUnits.WithStateChanges(upperUnits.InProgressOrDone(upperUnit)));

        /// <summary>Every item, whatever its state, each with its state changes.</summary>
        public IReadOnlyList<WorkItem> All(Unit unit) => OnTheLevelOf(unit,
            leafUnit => leafUnits.WithStateChangesAndStateEntry(leafUnit, leafUnits.All(leafUnit)),
            upperUnit => upperUnits.WithStateChanges(upperUnits.All(upperUnit)));

        /// <summary>The items themselves that were closed between two days, without their state changes.</summary>
        public IEnumerable<WorkItemBase> ClosedBetween(Unit unit, DateTime startDate, DateTime endDate) => OnTheLevelOf<IEnumerable<WorkItemBase>>(unit,
            leafUnit => leafUnits.ClosedBetween(leafUnit, startDate, endDate),
            upperUnit => upperUnits.ClosedBetween(upperUnit, startDate, endDate));

        /// <summary>
        /// The items themselves that had started by the end of a day, closed since or not, without their state changes.
        /// </summary>
        public IReadOnlyList<WorkItemBase> StartedBy(Unit unit, DateTime lastDay) => OnTheLevelOf<IReadOnlyList<WorkItemBase>>(unit,
            leafUnit => [.. leafUnits.StartedBy(leafUnit, lastDay)],
            upperUnit => [.. upperUnits.StartedBy(upperUnit, lastDay)]);

        /// <summary>Copies of the items closed between two days, each with its state changes.</summary>
        public IReadOnlyList<WorkItem> ClosedBetweenWithStateChanges(Unit unit, DateTime startDate, DateTime endDate) => OnTheLevelOf(unit,
            leafUnit => leafUnits.WithStateChangesAndStateEntry(leafUnit, [.. leafUnits.ClosedBetween(leafUnit, startDate, endDate)]),
            upperUnit => upperUnits.WithStateChanges([.. upperUnits.ClosedBetween(upperUnit, startDate, endDate)]));

        /// <summary>The one place that picks what to do by the level of a unit, and that refuses a unit of no level.</summary>
        internal static TAnswer OnTheLevelOf<TAnswer>(Unit unit, Func<Team, TAnswer> ofALeafUnit, Func<Portfolio, TAnswer> ofAnUpperUnit) => unit switch
        {
            Team leafUnit => ofALeafUnit(leafUnit),
            Portfolio upperUnit => ofAnUpperUnit(upperUnit),
            _ => throw new ArgumentException($"The items of unit {unit.Id} cannot be read: {unit.GetType().Name} is neither a leaf unit nor an upper unit. Add a reader for its items to {nameof(UnitItems)}.", nameof(unit)),
        };
    }
}
