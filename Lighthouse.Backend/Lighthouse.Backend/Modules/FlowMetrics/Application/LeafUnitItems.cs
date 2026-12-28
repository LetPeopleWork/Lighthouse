using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The Work Items of a leaf unit and their state changes.
    /// </summary>
    public class LeafUnitItems : ILeafUnitItems
    {
        private readonly IWorkItemRepository workItems;
        private readonly IWorkItemStateTransitionRepository stateChanges;
        private readonly ILighthouseClock clock;
        private readonly UnitMetricsCaches caches;
        private readonly ILogger<LeafUnitItems> logger;
        private readonly DailyCounts dailyCounts;
        private readonly CycleTimeSamples cycleTimeSamples;

        public LeafUnitItems(
            IWorkItemRepository workItems,
            IWorkItemStateTransitionRepository stateChanges,
            ILighthouseClock clock,
            UnitMetricsCaches caches,
            ILogger<LeafUnitItems> logger)
        {
            this.workItems = workItems;
            this.stateChanges = stateChanges;
            this.clock = clock;
            this.caches = caches;
            this.logger = logger;
            dailyCounts = new(clock);
            cycleTimeSamples = new(clock);
        }

        public IEnumerable<WorkItem> InProgressOn(Team leafUnit, DateTime day)
        {
            logger.LogDebug("Getting WIP snapshot for Unit {UnitName} at {EndDate}", leafUnit.Name, day.Date);

            return caches.Of(leafUnit).GetOrCalculate(leafUnit, $"WipSnapshot_{day:yyyy-MM-dd}", () =>
            {
                var items = InProgressOrDone(leafUnit);

                var snapshot = dailyCounts.GenerateWorkInProgressByDay(day, day, items)[0].OfType<WorkItem>().ToList();

                return InTheirStateOn(day, leafUnit, snapshot);
            }
            , logger);
        }

        public IReadOnlyList<CycleTimeWorkItem> CycleTimeData(Team leafUnit, DateTime startDate, DateTime endDate, int? definitionId = null)
        {
            logger.LogDebug("Getting Cycle Time Data for Unit {UnitName} between {StartDate} and {EndDate}", leafUnit.Name, startDate.Date, endDate.Date);

            if (definitionId.HasValue)
            {
                return caches.Of(leafUnit).GetOrCalculate(leafUnit, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.CycleTimeMeasureSuffix(definitionId)}", () =>
                    cycleTimeSamples.NamedCycleTimePopulation(leafUnit, definitionId.Value, startDate, endDate, CycleTimeItemsOf(leafUnit))
                        .Select(entry => new CycleTimeWorkItem(entry.Item, [entry.Value]))
                        .ToList(), logger);
            }

            return caches.Of(leafUnit).GetOrCalculate(leafUnit, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
                ComputeCycleTimeData(leafUnit, startDate, endDate), logger);
        }

        private CycleTimeItemSource<WorkItem> CycleTimeItemsOf(Team leafUnit) => new(
            (startDate, endDate) => ClosedBetween(leafUnit, startDate, endDate).ToList(),
            () => InProgressOrDone(leafUnit),
            items => WithStateChanges(leafUnit, items));

        private List<CycleTimeWorkItem> ComputeCycleTimeData(Team leafUnit, DateTime startDate, DateTime endDate)
        {
            var displayStatesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(leafUnit);
            var resolvedDefinitions = NamedCycleTimeCalculator.ResolveValidNamedDefinitions(leafUnit, displayStatesInOrder);

            var closedItems = ClosedBetween(leafUnit, startDate, endDate).ToList();
            var itemsWithTransitions = WithStateChanges(leafUnit, closedItems);

            return itemsWithTransitions
                .Select(item => new CycleTimeWorkItem(item, NamedCycleTimeCalculator.NamedValuesForItem(item, displayStatesInOrder, resolvedDefinitions, clock.Zone)))
                .ToList();
        }

        public IReadOnlyList<WorkItem> Done(Team leafUnit) => workItems.DoneItemsOfTeam(leafUnit.Id);

        public IReadOnlyList<WorkItem> InProgressOrDone(Team leafUnit) => workItems.DoingOrDoneItemsOfTeam(leafUnit.Id);

        public IReadOnlyList<WorkItem> ToDoOrInProgress(Team leafUnit) => workItems.ToDoOrDoingItemsOfTeam(leafUnit.Id);

        public int CountOfToDoOrInProgress(Team leafUnit) => workItems.CountToDoOrDoingItemsOfTeam(leafUnit.Id);

        public IReadOnlyList<WorkItem> All(Team leafUnit) => workItems.ItemsOfTeam(leafUnit.Id);

        public IReadOnlyList<WorkItem> Numbered(Team leafUnit, IReadOnlyCollection<int> ids) => workItems.ItemsOfLeafUnitWithIds(leafUnit.Id, ids);

        public IEnumerable<WorkItem> ClosedBetween(Team leafUnit, DateTime startDate, DateTime endDate)
            => dailyCounts.ClosedInDateRange(Done(leafUnit), startDate, endDate);

        public IEnumerable<WorkItem> StartedBy(Team leafUnit, DateTime lastDay)
            => dailyCounts.StartedBy(InProgressOrDone(leafUnit), lastDay);

        /// <summary>
        /// Copies of the items with their state changes. They do not say when an item entered its current state,
        /// because the lists of closed items answer without it.
        /// </summary>
        public List<WorkItem> WithStateChanges(Team leafUnit, IReadOnlyCollection<WorkItem> items)
        {
            var itemIds = items.Select(item => item.Id).ToHashSet();
            var changesByItem = StateHistory.GroupTransitionsByItem(stateChanges
                .TransitionsOfWorkItems(itemIds)
                .Select(change => (change.WorkItemId, change)));

            // Team can be unpopulated on items that were not loaded through the navigation property;
            // the owning unit is known by the caller either way, so fall back to it.
            return items
                .Select(item => new WorkItem(item, item.Team ?? leafUnit)
                {
                    Id = item.Id,
                    SyncedTransitions = changesByItem.TryGetValue(item.Id, out var changes) ? changes : [],
                })
                .ToList();
        }

        /// <summary>The same copies, each with the moment it entered its current state.</summary>
        public List<WorkItem> WithStateChangesAndStateEntry(Team leafUnit, IReadOnlyCollection<WorkItem> items)
        {
            var copies = WithStateChanges(leafUnit, items);

            foreach (var (copy, item) in copies.Zip(items))
            {
                copy.CurrentStateEnteredAt = item.CurrentStateEnteredAt;
            }

            return copies;
        }

        /// <summary>
        /// Rewrites each item's State / StateCategory / CurrentStateEnteredAt to what they were on
        /// <paramref name="asOf"/>, resolved from the synced state-transition history.
        /// </summary>
        /// <remarks>
        /// GenerateWorkInProgressByDay already picks the items that were in progress on that day, and
        /// their age is measured on that day too, but their State is whatever it is today. For any past
        /// range the selected items have usually moved on to a Done state since, so the aging chart —
        /// which buckets by state and drops anything outside the unit's DoingStates — would put them in
        /// no column at all and report "no work items in progress" while WIP-over-time showed them.
        ///
        /// Items with no transition at or before <paramref name="asOf"/> (synced before state history
        /// was captured, or a connector that supplies none) keep their current values — the exact
        /// behaviour that predates this projection, so the fallback cannot regress anything.
        /// </remarks>
        public List<WorkItem> InTheirStateOn(DateTime asOf, Team leafUnit, IReadOnlyCollection<WorkItem> items)
        {
            var copies = WithStateChangesAndStateEntry(leafUnit, items);
            var lists = leafUnit.CategoryLists();

            foreach (var item in copies)
            {
                if (StateHistory.ResolveStateAsOf(item.SyncedTransitions, asOf, clock.Zone) is not { } stateOnDay)
                {
                    continue;
                }

                item.State = stateOnDay.State;
                item.StateCategory = lists.CategoryOfDisplayName(stateOnDay.State);
                item.CurrentStateEnteredAt = stateOnDay.EnteredAt;
            }

            return copies;
        }
    }
}
