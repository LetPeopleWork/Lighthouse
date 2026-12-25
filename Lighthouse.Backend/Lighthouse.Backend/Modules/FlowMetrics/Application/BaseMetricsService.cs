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
    public abstract class BaseMetricsService(UnitMetricsCaches caches, IHowManyForecaster forecaster, ILighthouseClock clock)
    {
        // A derived service reads the caches and the clock from here. If it used its own constructor parameters
        // instead, each of the two would be kept twice, and the compiler warns about that.
        protected UnitMetricsCaches Caches { get; } = caches;

        protected ILighthouseClock Clock { get; } = clock;

        protected record InfoMetric(int Value);


        protected static IEnumerable<PercentileValue> BuildPercentiles(List<int> values) =>
        [
            new PercentileValue(50, PercentileCalculator.CalculatePercentile(values, 50)),
            new PercentileValue(70, PercentileCalculator.CalculatePercentile(values, 70)),
            new PercentileValue(85, PercentileCalculator.CalculatePercentile(values, 85)),
            new PercentileValue(95, PercentileCalculator.CalculatePercentile(values, 95)),
        ];

        /// <summary>
        /// The items a named Cycle Time is answered from: every candidate whose last forward crossing into the
        /// definition's end state falls on a day in the range, whether it was closed afterwards or not, each with its
        /// named value and ordered by the day it reached the end state. An unknown or invalid definition has no items.
        /// </summary>
        protected IReadOnlyList<NamedCycleTimeItem<TItem>> NamedCycleTimePopulation<TItem>(
            Unit owner,
            int definitionId,
            DateTime startDate,
            DateTime endDate,
            CycleTimeItemSource<TItem> source) where TItem : WorkItemBase
            => ReachedBetween(EveryItemThatReachedTheEndState(owner, definitionId, source), startDate, endDate);

        /// <summary>
        /// Loads the candidates and their transitions once, so that several periods can be answered from one load.
        /// </summary>
        protected Func<DateTime, DateTime, List<int>> NamedCycleTimesBetween<TItem>(
            Unit owner,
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
                .SelectMany(item => NamedCycleTimeCalculator.NamedValuesForItem(item, statesInOrder, requestedDefinition, Clock.Zone).Select(value => (item.Id, Value: value)))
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

        protected ForecastPredictabilityScore GetMultiItemForecastPredictabilityScore(Throughput throughput)
        {
            var numberOfDays = 30;

            var howManyForecast = forecaster.HowMany(throughput, numberOfDays);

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
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, Throughput> getThroughput,
            DateOnly? asOf = null)
        {
            return BuildDailyProcessBehaviourChart(owner, displayStart, displayEnd, (start, end) => getThroughput(start, end).ItemsPerDay, asOf);
        }

        protected ProcessBehaviourChart BuildDailyRunChartProcessBehaviourChart(
            Unit owner,
            DateTime displayStart,
            DateTime displayEnd,
            Func<DateTime, DateTime, RunChartData> getRunChartData,
            DateOnly? asOf = null)
        {
            return BuildDailyProcessBehaviourChart(owner, displayStart, displayEnd, (start, end) => ItemsPerDayOf(getRunChartData(start, end)), asOf);
        }

        protected sealed record ResolvedBaseline(DateTime? Start, DateTime? End, bool Configured, BaselineValidationResult Validation);

        protected ResolvedBaseline ResolveBaseline(Unit owner, DateTime displayStart, DateTime displayEnd, DateOnly? asOf)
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
            Unit owner,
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
            Unit owner,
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
            Unit owner,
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
            Unit owner,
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
            // Nothing closed before means there is no median to have risen from.
            var direction = previousPercentiles.Count == 0 ? "none" : DetermineIntCountDirection(currentMedian, previousMedian);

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
    }
}