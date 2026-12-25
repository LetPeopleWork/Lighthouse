using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Which items a Cycle Time is answered from, and which of them took unusually long.
    /// </summary>
    public class CycleTimeSamples(ILighthouseClock clock)
    {
        private readonly DailyCounts dailyCounts = new(clock);
        private readonly ProcessBehaviourCharts processBehaviourCharts = new(clock);

        /// <summary>
        /// The items a named Cycle Time is answered from: every candidate whose last forward crossing into the
        /// definition's end state falls on a day in the range, whether it was closed afterwards or not, each with its
        /// named value and ordered by the day it reached the end state. An unknown or invalid definition has no items.
        /// </summary>
        public IReadOnlyList<NamedCycleTimeItem<TItem>> NamedCycleTimePopulation<TItem>(
            Unit owner,
            int definitionId,
            DateTime startDate,
            DateTime endDate,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
            => ReachedBetween(EveryItemThatReachedTheEndState(owner, definitionId, source), startDate, endDate);

        /// <summary>
        /// Loads the candidates and their transitions once, so that several periods can be answered from one load.
        /// </summary>
        public Func<DateTime, DateTime, List<int>> NamedCycleTimesBetween<TItem>(
            Unit owner,
            int definitionId,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
        {
            var reached = EveryItemThatReachedTheEndState(owner, definitionId, source);

            return (startDate, endDate) => ReachedBetween(reached, startDate, endDate)
                .Select(entry => entry.Value.Days)
                .ToList();
        }

        private List<NamedCycleTimeItem<TItem>> EveryItemThatReachedTheEndState<TItem>(
            Unit owner,
            int definitionId,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
        {
            var statesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(owner);
            var requestedDefinition = NamedCycleTimeCalculator.ResolveValidNamedDefinitions(owner, statesInOrder)
                .Where(candidate => candidate.Id == definitionId)
                .ToList();
            if (requestedDefinition.Count == 0)
            {
                return [];
            }

            var candidates = source.Candidates();
            var namedValueById = source.WithTransitions(candidates)
                .SelectMany(item => NamedCycleTimeCalculator.NamedValuesForItem(item, statesInOrder, requestedDefinition, clock.Zone).Select(value => (item.Id, Value: value)))
                .ToDictionary(entry => entry.Id, entry => entry.Value);

            return candidates
                .Where(item => namedValueById.ContainsKey(item.Id))
                .Select(item => new NamedCycleTimeItem<TItem>(item, namedValueById[item.Id]))
                .OrderBy(entry => entry.Value.EndDate)
                .ThenBy(entry => entry.Item.Id)
                .ToList();
        }

        private List<NamedCycleTimeItem<TItem>> ReachedBetween<TItem>(
            IReadOnlyList<NamedCycleTimeItem<TItem>> reached,
            DateTime startDate,
            DateTime endDate) where TItem : WorkItemBase
        {
            var firstDay = DateOnly.FromDateTime(startDate);
            var lastDay = DateOnly.FromDateTime(endDate);

            return reached
                .Where(entry => dailyCounts.FallsOnDayBetween(entry.Value.EndDate, firstDay, lastDay))
                .ToList();
        }

        /// <summary>
        /// Judges the shown items against the same baseline the Cycle Time process behaviour chart uses. The default
        /// Cycle Time judges the items closed in each period, in closing order; a named one judges the items that
        /// reached its end state in each period, in the order they reached it. An unknown or invalid named Cycle Time
        /// has no limits.
        /// </summary>
        public OutlierVerdict BuildCycleTimeOutliers<TItem>(
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            int? definitionId,
            ICycleTimeOutlierDefinition outlierDefinition,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
        {
            var baseline = processBehaviourCharts.ResolveBaseline(owner, displayStart, displayEnd, null);
            if (!baseline.Validation.IsValid || !IsMeasurable(owner, definitionId))
            {
                return new OutlierVerdict.NoLimits();
            }

            var observationsBetween = CycleTimeObservationsBetween(owner, definitionId, source);
            var baselineCycleTimes = observationsBetween(baseline.Start!.Value, baseline.End!.Value)
                .Select(observation => observation.Days)
                .ToList();
            var shown = observationsBetween(displayStart, displayEnd);

            return outlierDefinition.Judge(baselineCycleTimes, shown);
        }

        private static bool IsMeasurable(Unit owner, int? definitionId)
            => !definitionId.HasValue
               || owner.CycleTimeDefinitions.Any(candidate => candidate.Id == definitionId.Value && owner.IsCycleTimeDefinitionValid(candidate));

        private Func<DateTime, DateTime, List<CycleTimeObservation>> CycleTimeObservationsBetween<TItem>(
            Unit owner,
            int? definitionId,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
        {
            if (definitionId.HasValue)
            {
                var reached = EveryItemThatReachedTheEndState(owner, definitionId.Value, source);

                return (startDate, endDate) => ReachedBetween(reached, startDate, endDate)
                    .Select(entry => new CycleTimeObservation(entry.Item.Id, entry.Value.Days))
                    .ToList();
            }

            return (startDate, endDate) => ProcessBehaviourCharts.InClosingOrder(source.ClosedBetween(startDate, endDate))
                .Select(item => (item.Id, Days: item.CycleTime(clock.Zone)))
                .Where(entry => entry.Days > 0)
                .Select(entry => new CycleTimeObservation(entry.Id, entry.Days))
                .ToList();
        }
    }
}
