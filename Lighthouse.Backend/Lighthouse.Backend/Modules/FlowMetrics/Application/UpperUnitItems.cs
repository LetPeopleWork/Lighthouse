using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The Features of an upper unit and their state changes.
    /// </summary>
    public class UpperUnitItems : IUpperUnitItems
    {
        private readonly IFeatureRepository features;
        private readonly IFeatureStateTransitionRepository stateChanges;
        private readonly ILighthouseClock clock;
        private readonly UnitMetricsCaches caches;
        private readonly ILogger<UpperUnitItems> logger;
        private readonly DailyCounts dailyCounts;
        private readonly CycleTimeSamples cycleTimeSamples;

        public UpperUnitItems(
            IFeatureRepository features,
            IFeatureStateTransitionRepository stateChanges,
            ILighthouseClock clock,
            UnitMetricsCaches caches,
            ILogger<UpperUnitItems> logger)
        {
            this.features = features;
            this.stateChanges = stateChanges;
            this.clock = clock;
            this.caches = caches;
            this.logger = logger;
            dailyCounts = new(clock);
            cycleTimeSamples = new(clock);
        }

        public IEnumerable<Feature> InProgressOn(Portfolio upperUnit, DateTime day)
        {
            logger.LogDebug("Getting WIP snapshot for Unit {UnitName} at {EndDate}", upperUnit.Name, day.Date);

            return caches.Of(upperUnit).GetOrCalculate(upperUnit, $"WipSnapshot_{day:yyyy-MM-dd}", () =>
            {
                var items = InProgressOrDone(upperUnit);

                return dailyCounts.GenerateWorkInProgressByDay(day, day, items)[0].OfType<Feature>();
            }
            , logger);
        }

        public IReadOnlyList<CycleTimeFeature> CycleTimeData(Portfolio upperUnit, DateTime startDate, DateTime endDate, int? definitionId = null)
        {
            logger.LogDebug("Getting Named Cycle Time Data for Unit {UnitName} between {StartDate} and {EndDate}", upperUnit.Name, startDate.Date, endDate.Date);

            if (definitionId.HasValue)
            {
                return caches.Of(upperUnit).GetOrCalculate(upperUnit, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.CycleTimeMeasureSuffix(definitionId)}", () =>
                    cycleTimeSamples.NamedCycleTimePopulation(upperUnit, definitionId.Value, startDate, endDate, CycleTimeItemsOf(upperUnit))
                        .Select(entry => new CycleTimeFeature(entry.Item, [entry.Value]))
                        .ToList(), logger);
            }

            return caches.Of(upperUnit).GetOrCalculate(upperUnit, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
                ComputeCycleTimeData(upperUnit, startDate, endDate), logger);
        }

        private CycleTimeItemSource<Feature> CycleTimeItemsOf(Portfolio upperUnit) => new(
            (startDate, endDate) => ClosedBetween(upperUnit, startDate, endDate).ToList(),
            () => InProgressOrDone(upperUnit),
            WithStateChanges);

        private List<CycleTimeFeature> ComputeCycleTimeData(Portfolio upperUnit, DateTime startDate, DateTime endDate)
        {
            var displayStatesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(upperUnit);
            var resolvedDefinitions = NamedCycleTimeCalculator.ResolveValidNamedDefinitions(upperUnit, displayStatesInOrder);

            var closedFeatures = ClosedBetween(upperUnit, startDate, endDate).ToList();
            var itemsWithTransitions = WithStateChanges(closedFeatures);
            var namedByItemId = itemsWithTransitions.ToDictionary(
                item => item.Id,
                item => (IReadOnlyList<NamedCycleTimeValue>)NamedCycleTimeCalculator.NamedValuesForItem(item, displayStatesInOrder, resolvedDefinitions, clock.Zone));

            return closedFeatures
                .Select(feature => new CycleTimeFeature(
                    feature,
                    namedByItemId.TryGetValue(feature.Id, out var named) ? named : []))
                .ToList();
        }

        public IReadOnlyList<Feature> Done(Portfolio upperUnit) => features.DoneFeaturesOfPortfolio(upperUnit.Id);

        public IReadOnlyList<Feature> InProgressOrDone(Portfolio upperUnit) => features.DoingOrDoneFeaturesOfPortfolio(upperUnit.Id);

        public IReadOnlyList<Feature> ToDoOrInProgress(Portfolio upperUnit) => features.ToDoOrDoingFeaturesOfPortfolio(upperUnit.Id);

        public IReadOnlyList<Feature> ToDoInProgressOrDone(Portfolio upperUnit) => features.ToDoDoingOrDoneFeaturesOfPortfolio(upperUnit.Id);

        public IReadOnlyList<Feature> All(Portfolio upperUnit) => features.EveryFeatureOfPortfolio(upperUnit.Id);

        public IReadOnlyList<Feature> Numbered(Portfolio upperUnit, IReadOnlyCollection<int> ids)
            => [.. features.FeaturesWithIds(ids).Where(feature => feature.HolderUnitId == upperUnit.Id)];

        public IEnumerable<Feature> ClosedBetween(Portfolio upperUnit, DateTime startDate, DateTime endDate)
            => dailyCounts.ClosedInDateRange(Done(upperUnit), startDate, endDate);

        public IEnumerable<Feature> StartedBy(Portfolio upperUnit, DateTime lastDay)
            => dailyCounts.StartedBy(InProgressOrDone(upperUnit), lastDay);

        /// <summary>
        /// Copies of the items with their state changes. They carry no estimate, so whatever reads an estimate asks
        /// for the items themselves.
        /// </summary>
        public List<WorkItem> WithStateChanges(IReadOnlyCollection<Feature> items)
        {
            var changesByItem = StateChangesOf(items);

            return items
                .Select(item => new WorkItem
                {
                    Id = item.Id,
                    ReferenceId = item.ReferenceId,
                    ParentReferenceId = item.ParentReferenceId,
                    Name = item.Name,
                    Type = item.Type,
                    State = item.State,
                    StateCategory = item.StateCategory,
                    Url = item.Url,
                    CreatedDate = item.CreatedDate,
                    StartedDate = item.StartedDate,
                    ClosedDate = item.ClosedDate,
                    CurrentStateEnteredAt = item.CurrentStateEnteredAt,
                    SyncedTransitions = changesByItem.TryGetValue(item.Id, out var changes) ? changes : [],
                })
                .ToList();
        }

        /// <summary>
        /// The state each of <paramref name="items"/> held on <paramref name="asOf"/>, keyed by the item's id. An item
        /// absent from the result has no history covering that day and keeps its current state.
        /// </summary>
        /// <remarks>
        /// The projection is handed out instead of written onto the Feature: see
        /// StateHistory.ResolveStateAsOf for why.
        /// </remarks>
        public IReadOnlyDictionary<int, StateAsOf> StatesOn(DateTime asOf, Portfolio upperUnit, IReadOnlyCollection<Feature> items)
        {
            return StateChangesOf(items)
                .Select(entry => (ItemId: entry.Key, StateOnDay: StateHistory.ResolveStateAsOf(entry.Value, asOf, clock.Zone)))
                .Where(entry => entry.StateOnDay != null)
                .ToDictionary(
                    entry => entry.ItemId,
                    entry => new StateAsOf(
                        entry.StateOnDay!.Value.State,
                        upperUnit.CategoryOfDisplayName(entry.StateOnDay.Value.State),
                        entry.StateOnDay.Value.EnteredAt));
        }

        private Dictionary<int, IReadOnlyList<WorkItemStateTransition>> StateChangesOf(IReadOnlyCollection<Feature> items)
        {
            var itemIds = items.Select(item => item.Id).ToHashSet();

            return StateHistory.GroupTransitionsByItem(stateChanges
                .TransitionsOfFeatures(itemIds)
                .Select(change => (change.FeatureId, ToWorkItemStateTransition(change))));
        }

        private static WorkItemStateTransition ToWorkItemStateTransition(FeatureStateTransition transition)
        {
            return new WorkItemStateTransition
            {
                WorkItemId = transition.FeatureId,
                FromState = transition.FromState,
                ToState = transition.ToState,
                TransitionedAt = transition.TransitionedAt,
            };
        }
    }
}
