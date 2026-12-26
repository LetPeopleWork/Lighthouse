using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Computes each metric for a unit on any level and remembers it until the unit's metrics are dropped. What differs
    /// by level stands in what it is handed: where the items are read and for how long an answer is remembered.
    /// </summary>
    public class UnitMetrics(
        ILogger<UnitMetrics> logger,
        UnitItems items,
        UnitMetricsCaches caches,
        IUnitThroughput throughput,
        IHowManyForecaster forecaster,
        ILighthouseClock clock,
        ICycleTimeOutlierDefinition? outlierDefinition = null)
        : IUnitMetrics
    {
        private static readonly IReadOnlyList<int> PacePercentiles = [50, 70, 85, 95];

        private readonly DailyCounts dailyCounts = new(clock);
        private readonly ProcessBehaviourCharts processBehaviourCharts = new(clock);
        private readonly CycleTimeSamples cycleTimeSamples = new(clock);
        private readonly EstimationCharts estimationCharts = new(clock);
        private readonly ICycleTimeOutlierDefinition cycleTimeOutlierDefinition = outlierDefinition ?? ICycleTimeOutlierDefinition.Default;

        public ProcessBehaviourChart ThroughputProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => Remembered(unit, $"ThroughputProcessBehaviour_{Dates(startDate, endDate)}{AskedOn(asOf)}", () =>
                processBehaviourCharts.BuildThroughputProcessBehaviourChart(unit, startDate, endDate, (start, end) => throughput.Of(unit, start, end), asOf));

        public ProcessBehaviourChart ArrivalsProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => Remembered(unit, $"ArrivalsProcessBehaviour_{Dates(startDate, endDate)}{AskedOn(asOf)}", () =>
                processBehaviourCharts.BuildDailyRunChartProcessBehaviourChart(unit, startDate, endDate, (start, end) => StartedItems(unit, start, end), asOf));

        public ProcessBehaviourChart WipProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => Remembered(unit, $"WipProcessBehaviour_{Dates(startDate, endDate)}{AskedOn(asOf)}", () =>
                processBehaviourCharts.BuildDailyRunChartProcessBehaviourChart(unit, startDate, endDate, (start, end) => WorkInProgressOverTime(unit, start, end), asOf));

        public ProcessBehaviourChart TotalWorkItemAgeProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => Remembered(unit, $"TotalWorkItemAgeProcessBehaviour_{Dates(startDate, endDate)}{AskedOn(asOf)}", () =>
                processBehaviourCharts.BuildTotalWorkItemAgeProcessBehaviourChart(unit, startDate, endDate, (start, end) => AgesPerDay(unit, start, end), asOf));

        public ProcessBehaviourChart CycleTimeProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => Remembered(unit, $"CycleTimeProcessBehaviour_{Dates(startDate, endDate)}{AskedOn(asOf)}", () =>
                processBehaviourCharts.BuildCycleTimeProcessBehaviourChart(unit, startDate, endDate, (start, end) => items.ClosedBetween(unit, start, end), asOf));

        public ThroughputInfoDto ThroughputComparison(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"ThroughputInfo_{Dates(startDate, endDate)}", () =>
            {
                var before = PeriodBefore(startDate, endDate);

                return PeriodComparison.BuildThroughputInfoDto(
                    throughput.Of(unit, startDate, endDate).Total, throughput.Of(unit, before.Start, before.End).Total, before.Days, startDate, endDate, before.Start, before.End);
            });

        public RunChartData StartedItems(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"StartedItems_{Dates(startDate, endDate)}", () =>
                new RunChartData(dailyCounts.GenerateStartedRunChart(startDate, endDate, items.StartedBy(unit, endDate))));

        public ArrivalsInfoDto ArrivalsComparison(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"ArrivalsInfo_{Dates(startDate, endDate)}", () =>
            {
                var before = PeriodBefore(startDate, endDate);

                return PeriodComparison.BuildArrivalsInfoDto(
                    StartedItems(unit, startDate, endDate).Total, StartedItems(unit, before.Start, before.End).Total, before.Days, startDate, endDate, before.Start, before.End);
            });

        public RunChartData WorkInProgressOverTime(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"WipOverTime_{Dates(startDate, endDate)}", () =>
                new RunChartData(dailyCounts.GenerateWorkInProgressByDay(startDate, endDate, items.StartedBy(unit, endDate))));

        public WipOverviewInfoDto WipComparison(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"WipOverviewInfo_{Dates(startDate, endDate)}", () =>
                PeriodComparison.BuildWipOverviewInfoDto(InProgressOn(unit, endDate).Count, InProgressOn(unit, startDate).Count, endDate, startDate));

        public int TotalWorkItemAge(Unit unit, DateTime endDate)
            => Remembered(unit, $"TotalWorkItemAge_{endDate:yyyy-MM-dd}", () => new TotalAge(AgesPerDay(unit, endDate, endDate).Values[0])).Days;

        public IReadOnlyList<int> DailyTotalWorkItemAge(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"TotalWorkItemAgeOverTime_{Dates(startDate, endDate)}", () => Array.AsReadOnly(AgesPerDay(unit, startDate, endDate).Values));

        public TotalWorkItemAgeInfoDto TotalWorkItemAgeComparison(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"TotalWorkItemAgeInfo_{Dates(startDate, endDate)}", () =>
                PeriodComparison.BuildTotalWorkItemAgeInfoDto(TotalWorkItemAge(unit, endDate), TotalWorkItemAge(unit, startDate), endDate, startDate));

        public IEnumerable<PercentileValue> WorkItemAgePercentiles(Unit unit, DateTime endDate)
            => Remembered(unit, $"WorkItemAgePercentiles_{endDate:yyyy-MM-dd}", () =>
            {
                // Measured on the last day of the selected range, not today: an item that was in progress on that day and
                // has closed since would have no age today and drop out. An age of zero means the item had not started on
                // that day, so it is left out.
                var ages = InProgressOn(unit, endDate).Select(item => item.AgeOnDay(clock.Zone, DateOnly.FromDateTime(endDate))).Where(age => age > 0).ToList();

                return StandardPercentiles.BuildPercentiles(ages);
            });

        public IEnumerable<PercentileValue> CycleTimePercentiles(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"CycleTimePercentiles_{Dates(startDate, endDate)}", () =>
            {
                var cycleTimes = items.ClosedBetween(unit, startDate, endDate).Select(item => item.CycleTime(clock.Zone)).Where(days => days > 0).ToList();

                return StandardPercentiles.PercentilesOrNone(cycleTimes);
            });

        public IEnumerable<PercentileValue> NamedCycleTimePercentiles(Unit unit, DateTime startDate, DateTime endDate, int definitionId)
            => Remembered(unit, $"NamedCycleTimePercentiles_{Dates(startDate, endDate)}{MetricsCacheKey.CycleTimeMeasureSuffix(definitionId)}", () =>
                NamedPercentilesBetween(unit, definitionId)(startDate, endDate));

        public CycleTimePercentilesInfoDto CycleTimePercentilesComparison(Unit unit, DateTime startDate, DateTime endDate, int? definitionId = null)
        {
            var namedDefinition = definitionId is > 0 ? definitionId : null;

            return Remembered(unit, $"CycleTimePercentilesInfo_{Dates(startDate, endDate)}{MetricsCacheKey.CycleTimeMeasureSuffix(namedDefinition)}", () =>
            {
                var before = PeriodBefore(startDate, endDate);
                var percentilesBetween = namedDefinition is { } named
                    ? NamedPercentilesBetween(unit, named)
                    : (start, end) => CycleTimePercentiles(unit, start, end);

                return PeriodComparison.BuildCycleTimePercentilesInfoDto(
                    [.. percentilesBetween(startDate, endDate)], [.. percentilesBetween(before.Start, before.End)], startDate, endDate, before.Start, before.End);
            });
        }

        public OutlierVerdict CycleTimeOutliers(Unit unit, DateTime startDate, DateTime endDate, int? definitionId)
            => Remembered(unit, $"CycleTimeOutliers_{Dates(startDate, endDate)}{MetricsCacheKey.CycleTimeMeasureSuffix(definitionId)}{AskedOn(null)}", () =>
                cycleTimeSamples.BuildCycleTimeOutliers(unit, startDate, endDate, definitionId, cycleTimeOutlierDefinition, CycleTimeItemsOf(unit)));

        public EstimationVsCycleTimeResponse EstimationVsCycleTime(UnitOnItsConnection unitOnItsConnection, DateTime startDate, DateTime endDate)
        {
            var unit = unitOnItsConnection.Unit;

            return Remembered(unit, $"EstimationVsCycleTime_{Dates(startDate, endDate)}", () =>
                estimationCharts.BuildEstimationVsCycleTimeResponse(unitOnItsConnection, items.ClosedBetween(unit, startDate, endDate)));
        }

        public IEnumerable<AgeInStatePercentilesDto> AgeInStatePercentiles(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"AgeInStatePercentiles_{Dates(startDate, endDate)}", () =>
                AgeInStateCalculator.ComputeAgeInStatePercentiles(
                    items.ClosedBetweenWithStateChanges(unit, startDate, endDate),
                    StatesInProgress(unit),
                    PacePercentiles,
                    [.. CycleTimePercentiles(unit, startDate, endDate)],
                    clock.Zone).ToList());

        public CumulativeStateTimeDto CumulativeStateTime(Unit unit, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null)
        {
            var definition = definitionId is > 0
                ? unit.CycleTimeDefinitions.FirstOrDefault(candidate => candidate.Id == definitionId && unit.IsCycleTimeDefinitionValid(candidate))
                : null;
            var statesOf = definition is null ? string.Empty : MetricsCacheKey.CycleTimeMeasureSuffix(definition.Id);

            return Remembered(unit, $"CumulativeStateTime_{Dates(startDate, endDate)}{MetricsCacheKey.SelectionCacheSuffix(itemIds)}{statesOf}", () =>
            {
                var states = definition is null ? StatesInProgress(unit) : StatesWithin(unit, definition);

                return new CumulativeStateTimeDto(CumulativeStateTimeCalculator.ComputeCumulativeStateTime(WorkedOnBetween(unit, startDate, endDate, itemIds), states, endDate));
            });
        }

        public CumulativeStateTimeItemsDto CumulativeStateTimeItems(Unit unit, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null)
            => Remembered(unit, $"CumulativeStateTime_Items_{state}_{Dates(startDate, endDate)}{MetricsCacheKey.SelectionCacheSuffix(itemIds)}", () =>
                new CumulativeStateTimeItemsDto(state, CumulativeStateTimeCalculator
                    .ComputeCumulativeStateTimeItems(WorkedOnBetween(unit, startDate, endDate, itemIds), state, endDate)
                    .OrderByDescending(item => item.DaysContributed)
                    .ToList()));

        public CumulativeStateTimeCandidatesDto CumulativeStateTimeCandidates(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"CumulativeStateTime_Candidates_{Dates(startDate, endDate)}", () =>
                new CumulativeStateTimeCandidatesDto(CumulativeStateTimeCalculator.ProjectCumulativeStateTimeCandidates(WorkedOnBetween(unit, startDate, endDate))));

        public FlowEfficiencyInfoDto FlowEfficiency(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"FlowEfficiencyInfo_{Dates(startDate, endDate)}", () =>
            {
                var timePerState = CumulativeStateTimeCalculator.ComputeCumulativeStateTime(WorkedOnBetween(unit, startDate, endDate), StatesInProgress(unit), endDate);

                return CumulativeStateTimeCalculator.ComputeFlowEfficiency(timePerState, unit.WaitStatesAsDisplayed(), unit.WaitStates.Count > 0);
            });

        public ForecastPredictabilityScore PredictabilityScore(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"ForecastPredictabilityScore_{Dates(startDate, endDate)}", () =>
                PredictabilityForecast.ScoreOf(ThroughputToForecastFrom(unit, startDate, endDate), forecaster));

        public PredictabilityScoreInfoDto PredictabilityScoreComparison(Unit unit, DateTime startDate, DateTime endDate)
            => Remembered(unit, $"PredictabilityScoreInfo_{Dates(startDate, endDate)}", () =>
            {
                var before = PeriodBefore(startDate, endDate);

                return PeriodComparison.BuildPredictabilityScoreInfoDto(
                    PredictabilityBetween(unit, startDate, endDate), PredictabilityBetween(unit, before.Start, before.End), startDate, endDate, before.Start, before.End);
            });

        public void DropRemembered(Unit unit) => caches.Of(unit).Drop(unit, logger);

        private TMetric Remembered<TMetric>(Unit unit, string metric, Func<TMetric> calculate) where TMetric : class
        {
            logger.LogDebug("Getting {Metric} for {UnitName}", metric, unit.Name);

            return caches.Of(unit).GetOrCalculate(unit, metric, calculate, logger);
        }

        private static string Dates(DateTime startDate, DateTime endDate) => $"{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}";

        private string AskedOn(DateOnly? asOf) => MetricsCacheKey.AsOfSuffix(asOf ?? clock.Today);

        private static (DateTime Start, DateTime End, int Days) PeriodBefore(DateTime startDate, DateTime endDate)
        {
            var days = (endDate.Date - startDate.Date).Days + 1;

            return (startDate.AddDays(-days), startDate.AddDays(-1), days);
        }

        private List<WorkItemBase> InProgressOn(Unit unit, DateTime day)
            => dailyCounts.GenerateWorkInProgressByDay(day, day, items.StartedBy(unit, day))[0];

        private (int[] Values, int[][] WorkItemIdsPerDay) AgesPerDay(Unit unit, DateTime startDate, DateTime endDate)
            => dailyCounts.GenerateTotalWorkItemAgeByDay(startDate, endDate, items.StartedBy(unit, endDate));

        // The candidates of a named Cycle Time are read with their state changes, so there is nothing left to add to them.
        private CycleTimeItemSource<WorkItemBase> CycleTimeItemsOf(Unit unit) => new(
            (startDate, endDate) => items.ClosedBetween(unit, startDate, endDate).ToList(),
            () => items.InProgressOrDone(unit),
            candidates => [.. candidates.Cast<WorkItem>()]);

        private Func<DateTime, DateTime, IEnumerable<PercentileValue>> NamedPercentilesBetween(Unit unit, int definitionId)
        {
            var cycleTimesBetween = cycleTimeSamples.NamedCycleTimesBetween(unit, definitionId, CycleTimeItemsOf(unit));

            return (startDate, endDate) => StandardPercentiles.PercentilesOrNone(cycleTimesBetween(startDate, endDate));
        }

        /// <summary>The items that left To Do and were worked on between two days, narrowed to the chosen ones if there are any.</summary>
        private List<WorkItem> WorkedOnBetween(Unit unit, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null)
        {
            var workedOn = items.All(unit)
                .Where(item => item.StateCategory != StateCategories.ToDo)
                .Where(item => CumulativeStateTimeCalculator.IntersectsWindow(item, startDate, endDate) || CumulativeStateTimeCalculator.IsInFlightAtWindowEnd(item, endDate))
                .ToList();

            return CumulativeStateTimeCalculator.NarrowToSelectedItems(workedOn, itemIds);
        }

        private static List<string> StatesInProgress(Unit unit) => unit.DisplayStatesFor(StateCategories.Doing);

        private static IReadOnlyList<string> StatesWithin(Unit unit, CycleTimeDefinition definition)
        {
            var statesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(unit);

            return NamedCycleTimeCalculator.ScopedCumulativeStateOrder(
                statesInOrder,
                NamedCycleTimeCalculator.ResolveBoundaryState(unit, statesInOrder, definition.StartState),
                NamedCycleTimeCalculator.ResolveBoundaryState(unit, statesInOrder, definition.EndState));
        }

        private PeriodScore PredictabilityBetween(Unit unit, DateTime startDate, DateTime endDate) => new(
            PredictabilityScore(unit, startDate, endDate).PredictabilityScore,
            ThroughputToForecastFrom(unit, startDate, endDate).Total > 0);

        // Only a leaf unit has a throughput filter. Asked for a unit of any level, the throughput comes unfiltered.
        private Throughput ThroughputToForecastFrom(Unit unit, DateTime startDate, DateTime endDate) => unit is Team leafUnit
            ? throughput.WithoutBlackoutDays(leafUnit, startDate, endDate, ThroughputFilterMode.RespectTeamSetting)
            : throughput.WithoutBlackoutDays(unit, startDate, endDate);

        private sealed record TotalAge(int Days);
    }
}
