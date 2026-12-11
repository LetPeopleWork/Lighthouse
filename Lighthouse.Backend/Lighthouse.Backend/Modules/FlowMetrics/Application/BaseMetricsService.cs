using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public abstract class BaseMetricsService(int refreshRateInMinutes, IServiceProvider serviceProvider, ILighthouseClock clock)
    {
        /// <summary>
        /// Derived services forward the clock here rather than capturing it themselves (CS9107).
        /// </summary>
        protected ILighthouseClock Clock { get; } = clock;

        private Cache<string, object> MetricsCache => field ??= serviceProvider.GetRequiredService<Cache<string, object>>();

        private IHowManyForecaster HowManyForecaster => field ??= serviceProvider.GetRequiredService<IHowManyForecaster>();

        protected record InfoMetric(int Value);

        protected static Dictionary<int, IReadOnlyList<WorkItemStateTransition>> GroupTransitionsByItem(
            IEnumerable<(int ItemId, WorkItemStateTransition Transition)> transitions)
        {
            return transitions
                .GroupBy(entry => entry.ItemId)
                .ToDictionary(
                    group => group.Key,
                    group => (IReadOnlyList<WorkItemStateTransition>)group
                        .Select(entry => entry.Transition)
                        .OrderBy(transition => transition.TransitionedAt)
                        .ToList());
        }

        /// <summary>
        /// The state an item was in on <paramref name="asOf"/>, or null when the history says nothing
        /// about that day and the caller should keep the item's current state.
        /// </summary>
        /// <remarks>
        /// Day granularity, deliberately: a transition part-way through the end date belongs to that
        /// day, matching how GenerateWorkInProgressByDay picks the population the caller is projecting.
        ///
        /// Teams and portfolios share this rule but apply it differently — a WorkItem can be copied
        /// wholesale, whereas a Feature cannot (its copy constructor drops Forecasts / FeatureWork /
        /// Portfolios that FeatureDto needs, and the entities are EF-tracked so mutating them would
        /// write the projection back to the database). Hence one rule, two applications.
        /// </remarks>
        protected static WorkItemStateTransition? ResolveStateAsOf(
            IReadOnlyList<WorkItemStateTransition> transitions, DateTime asOf)
        {
            return transitions
                .Where(transition => transition.TransitionedAt.Date <= asOf.Date)
                .OrderBy(transition => transition.TransitionedAt)
                .LastOrDefault();
        }

        protected static IEnumerable<AgeInStatePercentilesDto> ComputeAgeInStatePercentiles(
            IEnumerable<WorkItem> completedItemsInWindow,
            IReadOnlyList<string> doingStatesInOrder,
            IReadOnlyList<int> requestedPercentiles,
            IReadOnlyList<PercentileValue> cycleTimePercentiles)
        {
            var items = completedItemsInWindow.Where(item => item.StartedDate.HasValue).ToList();
            if (items.Count == 0 || doingStatesInOrder.Count == 0)
            {
                return [];
            }

            var lastStateIndex = doingStatesInOrder.Count - 1;
            var columns = new List<AgeInStatePercentilesDto>();

            for (var index = 0; index < doingStatesInOrder.Count; index++)
            {
                var state = doingStatesInOrder[index];

                if (index == lastStateIndex)
                {
                    columns.Add(new AgeInStatePercentilesDto(state, CloneCycleTimeColumn(cycleTimePercentiles)));
                    continue;
                }

                var observations = items
                    .Select(item => LastExitCumulativeAge(item, state))
                    .Where(age => age.HasValue)
                    .Select(age => age!.Value)
                    .ToList();

                if (observations.Count > 0)
                {
                    columns.Add(BuildAgeInStatePercentilesDto(state, observations, requestedPercentiles));
                }
            }

            return ClampPercentilesNonDecreasing(columns);
        }

        private static List<PercentileValue> CloneCycleTimeColumn(IReadOnlyList<PercentileValue> cycleTimePercentiles)
        {
            return cycleTimePercentiles
                .Select(percentile => new PercentileValue(percentile.Percentile, percentile.Value))
                .ToList();
        }

        private static int? LastExitCumulativeAge(WorkItem item, string state)
        {
            if (!item.StartedDate.HasValue)
            {
                return null;
            }

            var lastExit = item.SyncedTransitions
                .Where(transition => transition.FromState == state)
                .Select(transition => (DateTime?)transition.TransitionedAt)
                .DefaultIfEmpty(null)
                .Max();

            return lastExit.HasValue
                ? CumulativeAgeAtExit(item.StartedDate.Value, lastExit.Value)
                : null;
        }

        protected static IReadOnlyList<AgeInStatePercentilesDto> ClampPercentilesNonDecreasing(
            IReadOnlyList<AgeInStatePercentilesDto> orderedPercentilesByState)
        {
            var runningMaxByRank = new Dictionary<int, int>();
            var clamped = new List<AgeInStatePercentilesDto>(orderedPercentilesByState.Count);

            foreach (var statePercentiles in orderedPercentilesByState)
            {
                var clampedPercentiles = statePercentiles.Percentiles
                    .Select(percentile => ClampRank(percentile, runningMaxByRank))
                    .ToList();

                clamped.Add(new AgeInStatePercentilesDto(statePercentiles.State, clampedPercentiles));
            }

            return clamped;
        }

        private static PercentileValue ClampRank(PercentileValue percentile, Dictionary<int, int> runningMaxByRank)
        {
            var runningMax = runningMaxByRank.TryGetValue(percentile.Percentile, out var max) ? max : int.MinValue;
            var clampedValue = Math.Max(percentile.Value, runningMax);
            runningMaxByRank[percentile.Percentile] = clampedValue;

            return new PercentileValue(percentile.Percentile, clampedValue);
        }

        private static AgeInStatePercentilesDto BuildAgeInStatePercentilesDto(string state, List<int> observations, IReadOnlyList<int> requestedPercentiles)
        {
            var percentiles = requestedPercentiles
                .Select(percentile => new PercentileValue(percentile, PercentileCalculator.CalculatePercentile(observations, percentile)))
                .ToList();

            return new AgeInStatePercentilesDto(state, percentiles);
        }

        private static int CumulativeAgeAtExit(DateTime startedDate, DateTime exitedAt)
        {
            return (int)(exitedAt.Date - startedDate.Date).TotalDays + 1;
        }

        protected static IReadOnlyList<CumulativeStateTimeStateRowDto> ComputeCumulativeStateTime(
            IEnumerable<WorkItem> includedItems,
            IReadOnlyList<string> workflowStateOrder,
            DateTime nowSnapshot)
        {
            var items = includedItems.ToList();
            if (items.Count == 0)
            {
                return [];
            }

            var completedVisitsByState = GroupCompletedVisitDurationsByState(items);
            var ongoingByState = GroupOngoingContributionsByState(items, nowSnapshot);

            return workflowStateOrder
                .Select((state, order) => BuildCumulativeStateTimeRow(
                    state,
                    order,
                    completedVisitsByState.TryGetValue(state, out var completed) ? completed : [],
                    ongoingByState.TryGetValue(state, out var ongoing) ? ongoing : []))
                .ToList();
        }

        protected static FlowEfficiencyInfoDto ComputeFlowEfficiency(
            IReadOnlyList<CumulativeStateTimeStateRowDto> doingStateRows,
            IReadOnlyList<string> waitDisplayStates,
            bool isConfigured)
        {
            var totalDoingDays = doingStateRows.Sum(row => row.TotalDays);
            if (!isConfigured || totalDoingDays <= 0)
            {
                return new FlowEfficiencyInfoDto(isConfigured, HasDataInScope: totalDoingDays > 0, EfficiencyPercent: 0, totalDoingDays, WaitDays: 0);
            }

            var waitStateSet = waitDisplayStates.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var waitDays = doingStateRows
                .Where(row => waitStateSet.Contains(row.State))
                .Sum(row => row.TotalDays);

            var efficiencyPercent = (totalDoingDays - waitDays) / totalDoingDays * 100.0;

            return new FlowEfficiencyInfoDto(isConfigured, HasDataInScope: true, efficiencyPercent, totalDoingDays, waitDays);
        }

        private static Dictionary<string, List<double>> GroupOngoingContributionsByState(IEnumerable<WorkItem> items, DateTime nowSnapshot)
        {
            var byState = new Dictionary<string, List<double>>();

            foreach (var item in items.Where(IsInFlight))
            {
                if (!byState.TryGetValue(item.State, out var durations))
                {
                    durations = [];
                    byState[item.State] = durations;
                }

                durations.Add(OngoingDuration(item, nowSnapshot));
            }

            return byState;
        }

        protected static IReadOnlyList<CumulativeStateTimeItemDto> ComputeCumulativeStateTimeItems(
            IEnumerable<WorkItem> includedItems,
            string state,
            DateTime nowSnapshot)
        {
            return includedItems
                .Select(item => (item, days: ContributionForState(item, state, nowSnapshot)))
                .Where(entry => entry.days > 0)
                .Select(entry => new CumulativeStateTimeItemDto
                {
                    WorkItemId = entry.item.Id,
                    ReferenceId = entry.item.ReferenceId,
                    Title = entry.item.Name,
                    Type = entry.item.Type,
                    State = entry.item.State,
                    StateCategory = entry.item.StateCategory.ToString(),
                    Url = entry.item.Url,
                    DaysContributed = entry.days,
                })
                .ToList();
        }

        protected static IReadOnlyList<CumulativeStateTimeCandidateRowDto> ProjectCumulativeStateTimeCandidates(IEnumerable<WorkItem> includedItems)
        {
            return includedItems
                .Select(item => new CumulativeStateTimeCandidateRowDto(item.Id, item.ReferenceId, item.Name, item.Type))
                .ToList();
        }

        protected static List<WorkItem> NarrowToSelectedItems(List<WorkItem> includedItems, IReadOnlyList<int>? itemIds)
        {
            if (itemIds is not { Count: > 0 })
            {
                return includedItems;
            }

            var selection = itemIds.ToHashSet();
            return includedItems.Where(item => selection.Contains(item.Id)).ToList();
        }

        protected static string SelectionCacheSuffix(IReadOnlyList<int>? itemIds)
        {
            if (itemIds is not { Count: > 0 })
            {
                return string.Empty;
            }

            return $"_Selection_{string.Join("-", itemIds.OrderBy(id => id))}";
        }

        private static Dictionary<string, List<(int ItemId, double Days)>> GroupCompletedVisitDurationsByState(IEnumerable<WorkItem> items)
        {
            var byState = new Dictionary<string, List<(int ItemId, double Days)>>();

            foreach (var visit in items.SelectMany(CompletedVisits))
            {
                if (!byState.TryGetValue(visit.State, out var visits))
                {
                    visits = [];
                    byState[visit.State] = visits;
                }

                visits.Add((visit.ItemId, visit.Days));
            }

            return byState;
        }

        private static IEnumerable<(string State, int ItemId, double Days)> CompletedVisits(WorkItem item)
        {
            return RawCompletedVisits(item)
                .Select(visit => (visit.State, visit.ItemId, (visit.End - visit.Start).TotalDays));
        }

        private static DateTime? WorkflowEntryIntoFirstState(WorkItem item, List<WorkItemStateTransition> orderedTransitions)
        {
            var startedDate = item.StartedDate;

            // StartedDate is the entry into the first Doing state. If the first recorded state was
            // exited at or before then, it is a pre-Doing (To Do) state the item has occupied since it
            // was created — its entry is CreatedDate. Otherwise the first recorded state IS the first
            // Doing state, entered at StartedDate. This keeps the default Doing-only view anchored at
            // StartedDate while letting a named window that spans To Do states measure from creation.
            var firstStateLeftBeforeDoingStart = startedDate.HasValue
                && orderedTransitions.Count > 0
                && orderedTransitions[0].TransitionedAt <= startedDate.Value;

            return firstStateLeftBeforeDoingStart
                ? (item.CreatedDate ?? startedDate)
                : (startedDate ?? item.CreatedDate);
        }

        private static IEnumerable<(string State, int ItemId, DateTime Start, DateTime End)> RawCompletedVisits(WorkItem item)
        {
            var orderedTransitions = item.SyncedTransitions
                .OrderBy(transition => transition.TransitionedAt)
                .ToList();

            var entryIntoState = WorkflowEntryIntoFirstState(item, orderedTransitions);

            foreach (var transition in orderedTransitions)
            {
                if (entryIntoState.HasValue && !string.IsNullOrEmpty(transition.FromState))
                {
                    yield return (transition.FromState, item.Id, entryIntoState.Value, transition.TransitionedAt);
                }

                entryIntoState = transition.TransitionedAt;
            }
        }

        protected static IReadOnlyList<string> ScopedCumulativeStateOrder(IReadOnlyList<string> statesInOrder, string startState, string endState)
        {
            var startThreshold = PositionOf(statesInOrder, startState);
            var endThreshold = PositionOf(statesInOrder, endState);
            if (startThreshold < 0 || endThreshold <= startThreshold)
            {
                return [];
            }

            return statesInOrder.Skip(startThreshold).Take(endThreshold - startThreshold).ToList();
        }

        protected static IEnumerable<PercentileValue> BuildPercentiles(List<int> values) =>
        [
            new PercentileValue(50, PercentileCalculator.CalculatePercentile(values, 50)),
            new PercentileValue(70, PercentileCalculator.CalculatePercentile(values, 70)),
            new PercentileValue(85, PercentileCalculator.CalculatePercentile(values, 85)),
            new PercentileValue(95, PercentileCalculator.CalculatePercentile(values, 95)),
        ];

        protected static List<(int Id, string StartState, string EndState)> ResolveValidNamedDefinitions(
            WorkTrackingSystemOptionsOwner owner,
            IReadOnlyList<string> statesInOrder)
        {
            return owner.CycleTimeDefinitions
                .Where(owner.IsCycleTimeDefinitionValid)
                .Select(definition => (
                    definition.Id,
                    StartState: ResolveBoundaryState(owner, statesInOrder, definition.StartState),
                    EndState: ResolveBoundaryState(owner, statesInOrder, definition.EndState)))
                .ToList();
        }

        protected static List<NamedCycleTimeValue> NamedValuesForItem(
            WorkItem item,
            IReadOnlyList<string> statesInOrder,
            IReadOnlyList<(int Id, string StartState, string EndState)> definitions)
        {
            return definitions
                .Select(definition => (definition.Id, window: NamedCycleTimeWindow(item, statesInOrder, definition.StartState, definition.EndState)))
                .Where(entry => entry.window.HasValue)
                .Select(entry => new NamedCycleTimeValue(entry.Id, InclusiveDays(entry.window!.Value), entry.window.Value.End))
                .ToList();
        }

        /// <summary>
        /// The items a named Cycle Time is answered from: every candidate whose last forward crossing into the
        /// definition's end state falls on a day in the range, whether it was closed afterwards or not, each with its
        /// named value and ordered by the day it reached the end state. An unknown or invalid definition has no items.
        /// </summary>
        protected IReadOnlyList<NamedCycleTimeItem<TItem>> NamedCycleTimePopulation<TItem>(
            WorkTrackingSystemOptionsOwner owner,
            int definitionId,
            DateTime startDate,
            DateTime endDate,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
            => ReachedBetween(EveryItemThatReachedTheEndState(owner, definitionId, source), startDate, endDate);

        /// <summary>
        /// Loads the candidates and their transitions once, so that several periods can be answered from one load.
        /// </summary>
        protected Func<DateTime, DateTime, List<int>> NamedCycleTimesBetween<TItem>(
            WorkTrackingSystemOptionsOwner owner,
            int definitionId,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
        {
            var reached = EveryItemThatReachedTheEndState(owner, definitionId, source);

            return (startDate, endDate) => ReachedBetween(reached, startDate, endDate)
                .Select(entry => entry.Value.Days)
                .ToList();
        }

        protected static IEnumerable<PercentileValue> PercentilesOrNone(List<int> values)
            => values.Count == 0 ? [] : BuildPercentiles(values);

        private static List<NamedCycleTimeItem<TItem>> EveryItemThatReachedTheEndState<TItem>(
            WorkTrackingSystemOptionsOwner owner,
            int definitionId,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
        {
            var statesInOrder = DisplayStatesInOrder(owner);
            var requestedDefinition = ResolveValidNamedDefinitions(owner, statesInOrder)
                .Where(candidate => candidate.Id == definitionId)
                .ToList();
            if (requestedDefinition.Count == 0)
            {
                return [];
            }

            var candidates = source.Candidates();
            var namedValueById = source.WithTransitions(candidates)
                .SelectMany(item => NamedValuesForItem(item, statesInOrder, requestedDefinition).Select(value => (item.Id, Value: value)))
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
                .Where(entry => FallsOnDayBetween(entry.Value.EndDate, firstDay, lastDay))
                .ToList();
        }

        protected sealed record NamedCycleTimeItem<TItem>(TItem Item, NamedCycleTimeValue Value) where TItem : WorkItemBase;

        /// <summary>
        /// Where a service finds its items for a Cycle Time: the items closed between two dates, every item that may
        /// have reached a named end state, and how to attach the state transitions a named Cycle Time is measured on.
        /// </summary>
        protected sealed record CycleTimeItemSource<TItem>(
            Func<DateTime, DateTime, IReadOnlyCollection<TItem>> ClosedBetween,
            Func<IReadOnlyCollection<TItem>> Candidates,
            Func<IReadOnlyCollection<TItem>, IReadOnlyList<WorkItem>> WithTransitions) where TItem : WorkItemBase;

        protected static List<string> DisplayStatesInOrder(WorkTrackingSystemOptionsOwner owner)
            => owner.CategoryLists().DisplayStatesInWorkflowOrder();

        protected static string ResolveBoundaryState(WorkTrackingSystemOptionsOwner owner, IReadOnlyList<string> statesInOrder, string boundaryState)
            => owner.CategoryLists().WorkflowEntryFor(statesInOrder, boundaryState) ?? boundaryState;

        protected static int? NamedCycleTimeDays(WorkItem item, IReadOnlyList<string> statesInOrder, string startState, string endState)
        {
            var window = NamedCycleTimeWindow(item, statesInOrder, startState, endState);
            if (window == null)
            {
                return null;
            }

            return InclusiveDays(window.Value);
        }

        private static int InclusiveDays((DateTime Start, DateTime End) window)
            => (int)(window.End.Date - window.Start.Date).TotalDays + 1;

        protected static (DateTime Start, DateTime End)? NamedCycleTimeWindow(WorkItem item, IReadOnlyList<string> statesInOrder, string startState, string endState)
        {
            var startThreshold = PositionOf(statesInOrder, startState);
            var endThreshold = PositionOf(statesInOrder, endState);
            if (startThreshold < 0 || endThreshold <= startThreshold)
            {
                return null;
            }

            var stateEntries = OrderedStateEntries(item, statesInOrder).ToList();

            var startMoment = stateEntries
                .Where(entry => entry.Rank >= startThreshold)
                .Select(entry => (DateTime?)entry.EnteredAt)
                .FirstOrDefault();
            if (!startMoment.HasValue)
            {
                return null;
            }

            // The clock stops at the LAST forward crossing into the end boundary (an item that reaches
            // the end, is reopened below it, and reaches it again ends on the final re-close — aligning
            // with the default Cycle Time's ClosedDate and keeping a wider window from measuring shorter
            // than a narrower one). A re-stamp that never dropped below the boundary is NOT a new crossing,
            // so time spent sitting in the end state does not count towards the cycle time.
            DateTime? endMoment = null;
            var previousRank = int.MinValue;
            foreach (var entry in stateEntries)
            {
                var isForwardCrossing = previousRank < endThreshold && entry.Rank >= endThreshold;
                if (isForwardCrossing && entry.EnteredAt >= startMoment.Value)
                {
                    endMoment = entry.EnteredAt;
                }

                previousRank = entry.Rank;
            }

            if (!endMoment.HasValue)
            {
                return null;
            }

            return (startMoment.Value, endMoment.Value);
        }

        private static IEnumerable<(int Rank, DateTime EnteredAt)> OrderedStateEntries(WorkItem item, IReadOnlyList<string> statesInOrder)
        {
            var orderedTransitions = item.SyncedTransitions
                .OrderBy(transition => transition.TransitionedAt)
                .ToList();

            var workflowEntry = WorkflowEntryIntoFirstState(item, orderedTransitions);
            if (!workflowEntry.HasValue)
            {
                yield break;
            }

            var firstState = orderedTransitions.Count > 0 ? orderedTransitions[0].FromState : item.State;
            yield return (PositionOf(statesInOrder, firstState), workflowEntry.Value);

            foreach (var transition in orderedTransitions)
            {
                yield return (PositionOf(statesInOrder, transition.ToState), transition.TransitionedAt);
            }
        }

        private static int PositionOf(IReadOnlyList<string> statesInOrder, string state)
        {
            for (var index = 0; index < statesInOrder.Count; index++)
            {
                if (StateCategoryLists.IsSameState(statesInOrder[index], state))
                {
                    return index;
                }
            }

            return -1;
        }

        private static bool IsInFlight(WorkItem item)
        {
            return item.StateCategory == StateCategories.Doing && item.CurrentStateEnteredAt.HasValue;
        }

        private static double OngoingDuration(WorkItem item, DateTime nowSnapshot)
        {
            // An item that entered its current state after the window end has accrued no ongoing time
            // within the window — never a negative bar segment.
            return Math.Max(0, (nowSnapshot - item.CurrentStateEnteredAt!.Value).TotalDays);
        }

        private static double ContributionForState(WorkItem item, string state, DateTime nowSnapshot)
        {
            var completed = CompletedVisits(item)
                .Where(visit => visit.State == state)
                .Sum(visit => visit.Days);

            var ongoing = IsInFlight(item) && item.State == state
                ? OngoingDuration(item, nowSnapshot)
                : 0;

            return completed + ongoing;
        }

        private static CumulativeStateTimeStateRowDto BuildCumulativeStateTimeRow(
            string state,
            int workflowOrder,
            IReadOnlyList<(int ItemId, double Days)> completedVisits,
            List<double> ongoingDurations)
        {
            var completedContribution = completedVisits.Sum(visit => visit.Days);
            var ongoingContribution = ongoingDurations.Sum();
            var completedItemCount = completedVisits.Select(visit => visit.ItemId).Distinct().Count();

            return new CumulativeStateTimeStateRowDto(
                State: state,
                WorkflowOrder: workflowOrder,
                TotalDays: completedContribution + ongoingContribution,
                CompletedContributionDays: completedContribution,
                OngoingContributionDays: ongoingContribution,
                ItemCount: completedItemCount + ongoingDurations.Count,
                CompletedItemCount: completedItemCount,
                OngoingItemCount: ongoingDurations.Count,
                MeanDays: CumulativeMean(completedVisits),
                MedianDays: CumulativeMedian(completedVisits));
        }

        private static double CumulativeMean(IReadOnlyList<(int ItemId, double Days)> completedVisits)
        {
            return completedVisits.Count == 0 ? 0 : completedVisits.Average(visit => visit.Days);
        }

        private static double? CumulativeMedian(IReadOnlyList<(int ItemId, double Days)> completedVisits)
        {
            if (completedVisits.Count == 0)
            {
                return null;
            }

            var roundedDays = completedVisits.Select(visit => (int)Math.Round(visit.Days)).ToList();
            return PercentileCalculator.CalculatePercentile(roundedDays, 50);
        }

        protected ForecastPredictabilityScore GetMultiItemForecastPredictabilityScore(Throughput throughput)
        {
            var numberOfDays = 30;

            var howManyForecast = HowManyForecaster.HowMany(throughput, numberOfDays);

            return new ForecastPredictabilityScore(howManyForecast);
        }

        /// <summary>
        /// The day a process-behaviour question is asked about is part of what makes the answer, because
        /// whether a pinned reference stretch is still in reach is judged from it. Two reads of the same
        /// display window as of two different days are therefore two different charts, and the cache has
        /// to be able to tell them apart.
        /// </summary>
        protected string AsOfCacheKeyPart(DateOnly? asOf) => $"_asOf-{asOf ?? Clock.Today:yyyy-MM-dd}";

        protected ProcessBehaviourChart BuildThroughputProcessBehaviourChart(
            WorkTrackingSystemOptionsOwner owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, Throughput> getThroughput,
            DateOnly? asOf = null)
        {
            return BuildDailyProcessBehaviourChart(owner, displayStart, displayEnd, (start, end) => getThroughput(start, end).ItemsPerDay, asOf);
        }

        protected ProcessBehaviourChart BuildDailyRunChartProcessBehaviourChart(
            WorkTrackingSystemOptionsOwner owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, RunChartData> getRunChartData,
            DateOnly? asOf = null)
        {
            return BuildDailyProcessBehaviourChart(owner, displayStart, displayEnd, (start, end) => ItemsPerDayOf(getRunChartData(start, end)), asOf);
        }

        protected sealed record ResolvedBaseline(DateTime? Start, DateTime? End, bool Configured, BaselineValidationResult Validation);

        protected ResolvedBaseline ResolveBaseline(WorkTrackingSystemOptionsOwner owner, DateTime displayStart, DateTime displayEnd, DateOnly? asOf)
        {
            var today = asOf ?? Clock.Today;
            var configuredStart = owner.ProcessBehaviourChartBaselineStartDate;
            var configuredEnd = owner.ProcessBehaviourChartBaselineEndDate;

            if (configuredStart != null || configuredEnd != null)
            {
                var validation = BaselineValidationService.Validate(configuredStart, configuredEnd, owner.DoneItemsCutoffDays, today);
                return new ResolvedBaseline(configuredStart, configuredEnd, true, validation);
            }

            var displayWindowValidation = BaselineValidationService.ValidateDisplayWindowAsBaseline(displayStart, displayEnd, owner.DoneItemsCutoffDays, today);
            return new ResolvedBaseline(displayStart, displayEnd, false, displayWindowValidation);
        }

        protected static ProcessBehaviourChart InvalidBaselineChart(ResolvedBaseline baseline, XAxisKind xAxisKind)
        {
            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.BaselineInvalid,
                StatusReason = baseline.Validation.ErrorMessage,
                XAxisKind = xAxisKind,
                Average = 0,
                UpperNaturalProcessLimit = 0,
                LowerNaturalProcessLimit = 0,
                BaselineConfigured = baseline.Configured,
                DataPoints = [],
            };
        }

        private ProcessBehaviourChart BuildDailyProcessBehaviourChart(
            WorkTrackingSystemOptionsOwner owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, IReadOnlyList<IReadOnlyList<WorkItemBase>>> getItemsPerDay,
            DateOnly? asOf)
        {
            var baseline = ResolveBaseline(owner, displayStart, displayEnd, asOf);
            if (!baseline.Validation.IsValid)
            {
                return InvalidBaselineChart(baseline, XAxisKind.Date);
            }

            var baselineDays = getItemsPerDay(baseline.Start!.Value, baseline.End!.Value);
            var displayDays = getItemsPerDay(displayStart, displayEnd);

            var baselineValues = ExtractDailyCounts(baselineDays);
            var displayValues = ExtractDailyCounts(displayDays);

            var xmrResult = XmRCalculator.Calculate(baselineValues, displayValues);

            var dataPoints = BuildDataPoints(displayDays, displayStart, xmrResult);

            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = xmrResult.Average,
                UpperNaturalProcessLimit = xmrResult.UpperNaturalProcessLimit,
                LowerNaturalProcessLimit = xmrResult.LowerNaturalProcessLimit,
                BaselineConfigured = baseline.Configured,
                DataPoints = dataPoints,
            };
        }

        protected ProcessBehaviourChart BuildTotalWorkItemAgeProcessBehaviourChart(
            WorkTrackingSystemOptionsOwner owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, (int[] Values, int[][] WorkItemIdsPerDay)> getDailyValues,
            DateOnly? asOf = null)
        {
            var baseline = ResolveBaseline(owner, displayStart, displayEnd, asOf);
            if (!baseline.Validation.IsValid)
            {
                return InvalidBaselineChart(baseline, XAxisKind.Date);
            }

            var baselineResult = getDailyValues(baseline.Start!.Value, baseline.End!.Value);
            var displayResult = getDailyValues(displayStart, displayEnd);

            var xmrResult = XmRCalculator.Calculate(baselineResult.Values, displayResult.Values);

            var totalDays = displayResult.Values.Length;
            var dataPoints = new ProcessBehaviourChartDataPoint[totalDays];

            for (var i = 0; i < totalDays; i++)
            {
                var date = displayStart.AddDays(i).ToString("yyyy-MM-dd");
                dataPoints[i] = new ProcessBehaviourChartDataPoint(
                    date,
                    displayResult.Values[i],
                    xmrResult.SpecialCauseClassifications[i],
                    displayResult.WorkItemIdsPerDay[i]);
            }

            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.Date,
                Average = xmrResult.Average,
                UpperNaturalProcessLimit = xmrResult.UpperNaturalProcessLimit,
                LowerNaturalProcessLimit = xmrResult.LowerNaturalProcessLimit,
                BaselineConfigured = baseline.Configured,
                DataPoints = dataPoints,
            };
        }

        protected ProcessBehaviourChart BuildCycleTimeProcessBehaviourChart(
            WorkTrackingSystemOptionsOwner owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, IEnumerable<WorkItemBase>> getClosedItems,
            DateOnly? asOf = null)
        {
            var baseline = ResolveBaseline(owner, displayStart, displayEnd, asOf);
            if (!baseline.Validation.IsValid)
            {
                return InvalidBaselineChart(baseline, XAxisKind.DateTime);
            }

            var baselineItems = InClosingOrder(getClosedItems(baseline.Start!.Value, baseline.End!.Value)
                .Where(i => i.CycleTime(Clock.Zone) > 0))
                .ToList();

            var displayItems = InClosingOrder(getClosedItems(displayStart, displayEnd)
                .Where(i => i.CycleTime(Clock.Zone) > 0))
                .ToList();

            var baselineValues = baselineItems.Select(i => i.CycleTime(Clock.Zone)).ToArray();
            var displayValues = displayItems.Select(i => i.CycleTime(Clock.Zone)).ToArray();

            var xmrResult = XmRCalculator.Calculate(baselineValues, displayValues);

            var dataPoints = new ProcessBehaviourChartDataPoint[displayItems.Count];

            for (var i = 0; i < displayItems.Count; i++)
            {
                var item = displayItems[i];
                var xValue = item.ClosedDate!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ");
                dataPoints[i] = new ProcessBehaviourChartDataPoint(
                    xValue,
                    item.CycleTime(Clock.Zone),
                    xmrResult.SpecialCauseClassifications[i],
                    [item.Id]);
            }

            return new ProcessBehaviourChart
            {
                Status = BaselineStatus.Ready,
                XAxisKind = XAxisKind.DateTime,
                Average = xmrResult.Average,
                UpperNaturalProcessLimit = xmrResult.UpperNaturalProcessLimit,
                LowerNaturalProcessLimit = xmrResult.LowerNaturalProcessLimit,
                BaselineConfigured = baseline.Configured,
                DataPoints = dataPoints,
            };
        }

        /// <summary>
        /// Judges the shown items against the same baseline the Cycle Time process behaviour chart uses. The default
        /// Cycle Time judges the items closed in each period, in closing order; a named one judges the items that
        /// reached its end state in each period, in the order they reached it. An unknown or invalid named Cycle Time
        /// has no limits.
        /// </summary>
        protected OutlierVerdict BuildCycleTimeOutliers<TItem>(
            WorkTrackingSystemOptionsOwner owner,
            DateTime displayStart,
            DateTime displayEnd,
            int? definitionId,
            ICycleTimeOutlierDefinition outlierDefinition,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
        {
            var baseline = ResolveBaseline(owner, displayStart, displayEnd, null);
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

        protected static string CycleTimeMeasureCacheKeyPart(int? definitionId) => definitionId.HasValue ? $"_Def_{definitionId.Value}" : "_Default";

        private static bool IsMeasurable(WorkTrackingSystemOptionsOwner owner, int? definitionId)
            => !definitionId.HasValue
               || owner.CycleTimeDefinitions.Any(candidate => candidate.Id == definitionId.Value && owner.IsCycleTimeDefinitionValid(candidate));

        private Func<DateTime, DateTime, List<CycleTimeObservation>> CycleTimeObservationsBetween<TItem>(
            WorkTrackingSystemOptionsOwner owner,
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

            return (startDate, endDate) => InClosingOrder(source.ClosedBetween(startDate, endDate))
                .Select(item => (item.Id, Days: item.CycleTime(Clock.Zone)))
                .Where(entry => entry.Days > 0)
                .Select(entry => new CycleTimeObservation(entry.Id, entry.Days))
                .ToList();
        }

        private static IOrderedEnumerable<TItem> InClosingOrder<TItem>(IEnumerable<TItem> items) where TItem : WorkItemBase
            => items.OrderBy(item => item.ClosedDate).ThenBy(item => item.Id);

        private static IReadOnlyList<IReadOnlyList<WorkItemBase>> ItemsPerDayOf(RunChartData runChart)
            => [.. Enumerable.Range(0, runChart.History).Select(day => runChart.WorkItemsPerUnitOfTime[day])];

        private static int[] ExtractDailyCounts(IReadOnlyList<IReadOnlyList<WorkItemBase>> itemsPerDay)
            => [.. itemsPerDay.Select(items => items.Count)];

        private static ProcessBehaviourChartDataPoint[] BuildDataPoints(
            IReadOnlyList<IReadOnlyList<WorkItemBase>> displayDays,
            DateTime displayStart,
            XmRResult xmrResult)
        {
            var totalDays = displayDays.Count;
            var dataPoints = new ProcessBehaviourChartDataPoint[totalDays];

            for (var i = 0; i < totalDays; i++)
            {
                var date = displayStart.AddDays(i).ToString("yyyy-MM-dd");
                var workItems = displayDays[i];
                var workItemIds = workItems.Select(w => w.Id).ToArray();

                dataPoints[i] = new ProcessBehaviourChartDataPoint(
                    date,
                    workItems.Count,
                    xmrResult.SpecialCauseClassifications[i],
                    workItemIds);
            }

            return dataPoints;
        }

        protected Throughput GenerateThroughput(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            var itemsByDay = GenerateRunChartByDay(startDate, endDate, items, GetClosedIndexForItem);

            return new Throughput([.. Enumerable.Range(0, itemsByDay.Count).Select(day => itemsByDay[day])]);
        }

        protected Dictionary<int, List<WorkItemBase>> GenerateCreationRunChart(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            return GenerateRunChartByDay(startDate, endDate, items, GetCreatedIndexForItem);
        }

        protected Dictionary<int, List<WorkItemBase>> GenerateStartedRunChart(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            return GenerateRunChartByDay(startDate, endDate, items, GetStartedIndexForItem);
        }

        private static Dictionary<int, List<WorkItemBase>> GenerateRunChartByDay(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items, Func<DateTime, WorkItemBase, int> getDayIndex)
        {
            var totalDays = (endDate - startDate).Days + 1;

            var runChartData = InitializeRunChartDictionary(totalDays);

            foreach (var item in items)
            {
                var dayIndex = getDayIndex(startDate, item);
                if (dayIndex >= 0 && dayIndex < totalDays)
                {
                    runChartData[dayIndex].Add(item);
                }
            }

            return runChartData;
        }

        protected (int[] Values, int[][] WorkItemIdsPerDay) GenerateTotalWorkItemAgeByDay(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            var totalDays = (endDate - startDate).Days + 1;
            var values = new int[totalDays];
            var workItemIdsPerDay = new int[totalDays][];

            for (var index = 0; index < totalDays; index++)
            {
                var currentDate = startDate.AddDays(index);
                var itemsInProgressOnDay = items.Where(i => WasItemProgressOnDay(currentDate, i)).ToList();

                var currentDay = DateOnly.FromDateTime(currentDate);
                var totalAge = itemsInProgressOnDay.Sum(item => AgeInDaysOn(currentDay, item.StartedDate ?? item.CreatedDate));

                values[index] = totalAge;
                workItemIdsPerDay[index] = itemsInProgressOnDay.Select(i => i.Id).ToArray();
            }

            return (values, workItemIdsPerDay);
        }

        protected Dictionary<int, List<WorkItemBase>> GenerateWorkInProgressByDay(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            var totalDays = (endDate - startDate).Days + 1;
            var runChartData = InitializeRunChartDictionary(totalDays);

            for (var index = 0; index < totalDays; index++)
            {
                var currentDate = startDate.AddDays(index);
                var itemsInProgressOnDay = items.Where(i => WasItemProgressOnDay(currentDate, i));

                runChartData[index].AddRange(itemsInProgressOnDay);
            }

            return runChartData;
        }

        protected IEnumerable<TItem> ClosedInDateRange<TItem>(IEnumerable<TItem> items, DateTime startDate, DateTime endDate) where TItem : WorkItemBase
        {
            var firstDay = DateOnly.FromDateTime(startDate);
            var lastDay = DateOnly.FromDateTime(endDate);

            return items.Where(item => WasClosedBetween(item, firstDay, lastDay));
        }

        protected IEnumerable<TItem> InSizeChartWindow<TItem>(IEnumerable<TItem> items, DateTime startDate, DateTime endDate) where TItem : WorkItemBase
        {
            var firstDay = DateOnly.FromDateTime(startDate);
            var lastDay = DateOnly.FromDateTime(endDate);

            return items.Where(item =>
                (item.StateCategory == StateCategories.Done && WasClosedBetween(item, firstDay, lastDay)) ||
                item.StateCategory == StateCategories.ToDo ||
                item.StateCategory == StateCategories.Doing);
        }

        // The stored close instant is reduced to a day once, in the instance's time zone, and compared
        // against day bounds the caller already reduced, so a late-evening close lands on its local day.
        private bool WasClosedBetween(WorkItemBase item, DateOnly firstDay, DateOnly lastDay)
            => item.ClosedDate.HasValue && FallsOnDayBetween(item.ClosedDate.Value, firstDay, lastDay);

        private bool FallsOnDayBetween(DateTime instant, DateOnly firstDay, DateOnly lastDay)
        {
            var day = Clock.ToInstanceDay(instant);

            return day >= firstDay && day <= lastDay;
        }

        private int GetClosedIndexForItem(DateTime startDate, WorkItemBase item)
        {
            return GetDateIndexBasedOnStartDate(startDate, item.ClosedDate);
        }

        private int GetCreatedIndexForItem(DateTime startDate, WorkItemBase item)
        {
            return GetDateIndexBasedOnStartDate(startDate, item.CreatedDate);
        }

        private int GetStartedIndexForItem(DateTime startDate, WorkItemBase item)
        {
            return GetDateIndexBasedOnStartDate(startDate, item.StartedDate);
        }

        private int GetDateIndexBasedOnStartDate(DateTime startDate, DateTime? date)
        {
            if (!date.HasValue)
            {
                return -1;
            }

            return Clock.ToInstanceDay(date.Value).DayNumber - DateOnly.FromDateTime(startDate).DayNumber;
        }

        private int AgeInDaysOn(DateOnly day, DateTime? startedAt)
        {
            if (!startedAt.HasValue)
            {
                return 1;
            }

            return day.DayNumber - Clock.ToInstanceDay(startedAt.Value).DayNumber + 1;
        }

        private bool WasItemProgressOnDay(DateTime day, WorkItemBase item)
        {
            var startedDate = item.StartedDate ?? item.CreatedDate;

            // Item not started --> Can't be in progress
            if (!startedDate.HasValue)
            {
                return false;
            }

            if (!item.ClosedDate.HasValue && item.StateCategory == StateCategories.Done)
            {
                return false;
            }

            var instanceDay = DateOnly.FromDateTime(day);
            var wasStartedOnOrAfterDay = Clock.ToInstanceDay(startedDate.Value) <= instanceDay;
            var wasClosedOnOrAfterDay = !item.ClosedDate.HasValue || Clock.ToInstanceDay(item.ClosedDate.Value) > instanceDay;

            return wasStartedOnOrAfterDay && wasClosedOnOrAfterDay;
        }

        protected TMetric GetFromCacheIfExists<TMetric, TEntity>(TEntity entity, string metricIdentifier, Func<TMetric> calculateMetric, ILogger logger) where TMetric : class where TEntity : class, IEntity
        {
            var cacheKey = MetricsCacheKey.For(entity, metricIdentifier);

            var cachedMetric = GetMetricFromCache<TMetric>(cacheKey);

            if (cachedMetric != null)
            {
                logger.LogDebug("Found {CacheKey} in Cache - Don't calculate", cacheKey);
                return cachedMetric;
            }

            logger.LogDebug("Did not find {CacheKey} in Cache - Recalculating", cacheKey);
            var metric = calculateMetric();

            StoreMetricInCache(cacheKey, metric);

            return metric;
        }

        protected void InvalidateMetrics<TEntity>(TEntity entity, ILogger logger) where TEntity : class, IEntity
        {
            logger.LogDebug("Invalidating Metrics for Entity Id: {EntityId}", entity.Id);
            var ownerPrefix = MetricsCacheKey.PrefixFor(entity);
            var entityKeys = MetricsCache.Keys.Where(k => k.StartsWith(ownerPrefix)).ToList();
            foreach (var entry in entityKeys)
            {
                MetricsCache.Remove(entry);
            }
        }

        protected static ThroughputInfoDto BuildThroughputInfoDto(
            int currentTotal,
            int previousTotal,
            int periodDays,
            DateTime currentStart,
            DateTime currentEnd,
            DateTime previousStart,
            DateTime previousEnd)
        {
            var direction = DetermineIntCountDirection(currentTotal, previousTotal);
            var dailyAverage = Math.Round((double)currentTotal / periodDays, 1);

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";
            var percentageDelta = ComputePercentageDelta(currentTotal, previousTotal);

            var comparison = new InfoWidgetComparisonDto(
                direction,
                "Total Throughput",
                currentLabel,
                currentTotal.ToString(),
                previousLabel,
                previousTotal.ToString(),
                percentageDelta,
                null);

            return new ThroughputInfoDto(currentTotal, dailyAverage, comparison);
        }

        protected static ArrivalsInfoDto BuildArrivalsInfoDto(
            int currentTotal,
            int previousTotal,
            int periodDays,
            DateTime currentStart,
            DateTime currentEnd,
            DateTime previousStart,
            DateTime previousEnd)
        {
            var direction = DetermineIntCountDirection(currentTotal, previousTotal);
            var dailyAverage = Math.Round((double)currentTotal / periodDays, 1);

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";
            var percentageDelta = ComputePercentageDelta(currentTotal, previousTotal);

            var comparison = new InfoWidgetComparisonDto(
                direction,
                "Total Arrivals",
                currentLabel,
                currentTotal.ToString(),
                previousLabel,
                previousTotal.ToString(),
                percentageDelta,
                null);

            return new ArrivalsInfoDto(currentTotal, dailyAverage, comparison);
        }

        private static string DetermineIntCountDirection(int current, int previous)
        {
            if (previous == 0)
            {
                return current == 0 ? "flat" : "up";
            }
            if (current > previous) return "up";
            if (current < previous) return "down";
            return "flat";
        }

        protected static WipOverviewInfoDto BuildWipOverviewInfoDto(
            int currentCount, int previousCount, DateTime asOfDate, DateTime previousDate)
        {
            var direction = DetermineIntCountDirection(currentCount, previousCount);
            var percentageDelta = ComputePercentageDelta(currentCount, previousCount);
            var comparison = new InfoWidgetComparisonDto(
                direction, "WIP", $"{asOfDate:yyyy-MM-dd}", currentCount.ToString(),
                $"{previousDate:yyyy-MM-dd}", previousCount.ToString(), percentageDelta, null);
            return new WipOverviewInfoDto(currentCount, comparison);
        }

        protected static FeaturesWorkedOnInfoDto BuildFeaturesWorkedOnInfoDto(
            int currentCount, int previousCount, DateTime asOfDate, DateTime previousDate)
        {
            var direction = DetermineIntCountDirection(currentCount, previousCount);
            var percentageDelta = ComputePercentageDelta(currentCount, previousCount);
            var comparison = new InfoWidgetComparisonDto(
                direction, "Features Being Worked On", $"{asOfDate:yyyy-MM-dd}", currentCount.ToString(),
                $"{previousDate:yyyy-MM-dd}", previousCount.ToString(), percentageDelta, null);
            return new FeaturesWorkedOnInfoDto(currentCount, comparison);
        }

        protected static TotalWorkItemAgeInfoDto BuildTotalWorkItemAgeInfoDto(
            int currentAge, int previousAge, DateTime asOfDate, DateTime previousDate)
        {
            var direction = DetermineIntCountDirection(currentAge, previousAge);
            var percentageDelta = ComputePercentageDelta(currentAge, previousAge);
            var comparison = new InfoWidgetComparisonDto(
                direction, "Total Work Item Age", $"{asOfDate:yyyy-MM-dd}", currentAge.ToString(),
                $"{previousDate:yyyy-MM-dd}", previousAge.ToString(), percentageDelta, null);
            return new TotalWorkItemAgeInfoDto(currentAge, comparison);
        }

        protected static PredictabilityScoreInfoDto BuildPredictabilityScoreInfoDto(
            double currentScore, double previousScore,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
        {
            var currentPct = (int)Math.Round(currentScore * 100);
            var previousPct = (int)Math.Round(previousScore * 100);
            string direction;
            if (Math.Abs(currentPct - previousPct) <= 5) direction = "flat";
            else if (currentPct > previousPct) direction = "up";
            else direction = "down";

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";
            var percentageDelta = $"{(currentPct - previousPct):+#;-#;0}pp";

            var comparison = new InfoWidgetComparisonDto(
                direction, "Predictability Score", currentLabel, $"{currentPct}%",
                previousLabel, $"{previousPct}%", percentageDelta, null);
            return new PredictabilityScoreInfoDto(currentScore, comparison);
        }

        protected static CycleTimePercentilesInfoDto BuildCycleTimePercentilesInfoDto(
            List<PercentileValue> currentPercentiles,
            List<PercentileValue> previousPercentiles,
            DateTime currentStart, DateTime currentEnd,
            DateTime previousStart, DateTime previousEnd)
        {
            var percentileDtos = currentPercentiles
                .Select(p => new PercentileValueDto(p.Percentile, p.Value))
                .ToArray();

            // An empty CURRENT period has no trend to report, whatever the previous period held.
            // The median below falls back to 0 when the list is empty, and 0 compares as "faster"
            // than any real previous median - an absent period would render as an improvement.
            if (currentPercentiles.Count == 0)
            {
                var emptyComparison = new InfoWidgetComparisonDto(
                    "none", "Cycle Time Percentiles", null, null, null, null, null, null);
                return new CycleTimePercentilesInfoDto(percentileDtos, emptyComparison);
            }

            var detailRows = currentPercentiles
                .Select(cp =>
                {
                    var pp = previousPercentiles.FirstOrDefault(p => p.Percentile == cp.Percentile);
                    return new TrendDetailRowDto(
                        $"{cp.Percentile}th",
                        cp.Value.ToString(),
                        pp?.Value.ToString() ?? "–");
                })
                .ToArray();

            var currentMedian = currentPercentiles.FirstOrDefault(p => p.Percentile == 50)?.Value ?? 0;
            var previousMedian = previousPercentiles.FirstOrDefault(p => p.Percentile == 50)?.Value ?? 0;
            var direction = DetermineIntCountDirection(currentMedian, previousMedian);

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";

            var comparison = new InfoWidgetComparisonDto(
                direction, "Cycle Time Percentiles", currentLabel, null,
                previousLabel, null, null, detailRows);

            return new CycleTimePercentilesInfoDto(percentileDtos, comparison);
        }

        private static string? ComputePercentageDelta(int current, int previous)
        {
            if (previous == 0) return null;
            var delta = (double)(current - previous) / previous * 100;
            var sign = delta >= 0 ? "+" : "";
            return $"{sign}{delta:F1}%";
        }

        protected static FeatureSizePercentilesInfoDto BuildFeatureSizePercentilesInfoDto(
            List<PercentileValue> currentPercentiles,
            List<PercentileValue> previousPercentiles,
            DateTime currentStart,
            DateTime currentEnd,
            DateTime previousStart,
            DateTime previousEnd)
        {
            var percentileDtos = currentPercentiles
                .Select(p => new PercentileValueDto(p.Percentile, p.Value))
                .ToArray();

            if (currentPercentiles.Count == 0 && previousPercentiles.Count == 0)
            {
                var emptyComparison = new InfoWidgetComparisonDto(
                    "none",
                    "Feature Size Percentiles",
                    null, null, null, null, null, null);
                return new FeatureSizePercentilesInfoDto(percentileDtos, emptyComparison);
            }

            var detailRows = currentPercentiles
                .Select(cp =>
                {
                    var pp = previousPercentiles.FirstOrDefault(p => p.Percentile == cp.Percentile);
                    return new TrendDetailRowDto(
                        $"{cp.Percentile}th",
                        cp.Value.ToString(),
                        pp?.Value.ToString() ?? "–");
                })
                .ToArray();

            // Direction based on median (50th) percentile comparison
            var currentMedian = currentPercentiles.FirstOrDefault(p => p.Percentile == 50)?.Value ?? 0;
            var previousMedian = previousPercentiles.FirstOrDefault(p => p.Percentile == 50)?.Value ?? 0;
            var direction = DetermineIntCountDirection(currentMedian, previousMedian);

            var currentLabel = $"{currentStart:yyyy-MM-dd} – {currentEnd:yyyy-MM-dd}";
            var previousLabel = $"{previousStart:yyyy-MM-dd} – {previousEnd:yyyy-MM-dd}";

            var comparison = new InfoWidgetComparisonDto(
                direction,
                "Feature Size Percentiles",
                currentLabel,
                null,
                previousLabel,
                null,
                null,
                detailRows);

            return new FeatureSizePercentilesInfoDto(percentileDtos, comparison);
        }

        protected EstimationVsCycleTimeResponse BuildEstimationVsCycleTimeResponse(
            UnitOnItsConnection owner,
            IEnumerable<WorkItemBase> closedItems)
        {
            var items = closedItems.ToList();
            var batchResult = EstimateNormalizer.EstimatesOf(owner, items);

            if (batchResult == null)
            {
                return new EstimationVsCycleTimeResponse(
                    EstimationVsCycleTimeStatus.NotConfigured,
                    new EstimationVsCycleTimeDiagnostics(0, 0, 0, 0),
                    owner.EstimationUnit,
                    owner.UseNonNumericEstimation,
                    owner.EstimationCategoryValues,
                    []);
            }

            if (items.Count == 0)
            {
                return new EstimationVsCycleTimeResponse(
                    EstimationVsCycleTimeStatus.NoData,
                    new EstimationVsCycleTimeDiagnostics(0, 0, 0, 0),
                    owner.EstimationUnit,
                    owner.UseNonNumericEstimation,
                    owner.EstimationCategoryValues,
                    []);
            }

            var diagnostics = new EstimationVsCycleTimeDiagnostics(
                batchResult.TotalCount,
                batchResult.MappedCount,
                batchResult.UnmappedCount,
                batchResult.InvalidCount);

            // Group mapped items by (estimationNumericValue, cycleTime) to create data points
            var dataPoints = new List<EstimationVsCycleTimeDataPoint>();
            var groupedItems = new Dictionary<(double EstimationValue, int CycleTime), (string DisplayValue, List<int> WorkItemIds)>();

            for (var i = 0; i < items.Count; i++)
            {
                var normResult = batchResult.Results[i];
                if (normResult.Status != EstimateNormalizationStatus.Mapped)
                {
                    continue;
                }

                var key = (normResult.NumericValue, items[i].CycleTime(Clock.Zone));
                if (!groupedItems.TryGetValue(key, out var group))
                {
                    group = (normResult.DisplayValue, new List<int>());
                    groupedItems[key] = group;
                }

                group.WorkItemIds.Add(items[i].Id);
            }

            foreach (var kvp in groupedItems)
            {
                dataPoints.Add(new EstimationVsCycleTimeDataPoint(
                    kvp.Value.WorkItemIds.ToArray(),
                    kvp.Key.EstimationValue,
                    kvp.Value.DisplayValue,
                    kvp.Key.CycleTime));
            }

            var status = dataPoints.Count > 0
                ? EstimationVsCycleTimeStatus.Ready
                : EstimationVsCycleTimeStatus.NoData;

            return new EstimationVsCycleTimeResponse(
                status,
                diagnostics,
                owner.EstimationUnit,
                owner.UseNonNumericEstimation,
                owner.EstimationCategoryValues,
                dataPoints);
        }

        protected static FeatureSizeEstimationResponse BuildFeatureSizeEstimationResponse(
            UnitOnItsConnection owner,
            IEnumerable<WorkItemBase> allFeatures)
        {
            var items = allFeatures.ToList();
            var batchResult = EstimateNormalizer.EstimatesOf(owner, items);

            if (batchResult == null)
            {
                return new FeatureSizeEstimationResponse(
                    EstimationVsCycleTimeStatus.NotConfigured,
                    owner.EstimationUnit,
                    owner.UseNonNumericEstimation,
                    [.. owner.EstimationCategoryValues],
                    []);
            }

            if (items.Count == 0)
            {
                return new FeatureSizeEstimationResponse(
                    EstimationVsCycleTimeStatus.NoData,
                    owner.EstimationUnit,
                    owner.UseNonNumericEstimation,
                    [.. owner.EstimationCategoryValues],
                    []);
            }

            var featureEstimations = new List<FeatureEstimationDataPoint>();

            for (var i = 0; i < items.Count; i++)
            {
                var normResult = batchResult.Results[i];
                if (normResult.Status != EstimateNormalizationStatus.Mapped)
                {
                    continue;
                }

                featureEstimations.Add(new FeatureEstimationDataPoint(
                    items[i].Id,
                    normResult.NumericValue,
                    normResult.DisplayValue));
            }

            var status = featureEstimations.Count > 0
                ? EstimationVsCycleTimeStatus.Ready
                : EstimationVsCycleTimeStatus.NoData;

            return new FeatureSizeEstimationResponse(
                status,
                owner.EstimationUnit,
                owner.UseNonNumericEstimation,
                [.. owner.EstimationCategoryValues],
                featureEstimations);
        }

        private static Dictionary<int, List<WorkItemBase>> InitializeRunChartDictionary(int totalDays)
        {
            var runChartData = new Dictionary<int, List<WorkItemBase>>();

            for (var index = 0; index < totalDays; index++)
            {
                runChartData[index] = new List<WorkItemBase>();
            }

            return runChartData;
        }

        private void StoreMetricInCache<TMetric>(string key, TMetric metric) where TMetric : class
        {
            MetricsCache.Remove(key);
            MetricsCache.Store(key, metric, TimeSpan.FromMinutes(refreshRateInMinutes));
        }

        private TMetric? GetMetricFromCache<TMetric>(string key) where TMetric : class
        {
            var metric = MetricsCache.Get(key);

            return metric as TMetric;
        }
    }
}