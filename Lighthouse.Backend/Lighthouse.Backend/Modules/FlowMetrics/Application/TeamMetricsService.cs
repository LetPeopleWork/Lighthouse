using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
#pragma warning disable S107 // Bug #5567 adds the clock as the named seam for "which calendar day is it?"; folding it into an aggregate with the unrelated repositories would hide it.
    public class TeamMetricsService(
        ILogger<TeamMetricsService> logger,
        IUnitMetrics unitMetrics,
        LeafUnitItems leafUnitItems,
        IFeatureRepository featureRepository,
        UnitMetricsCaches caches,
        IUnitThroughput unitThroughput,
        IHowManyForecaster forecaster,
        ITeamForecastWindow teamForecastWindow,
        ILighthouseClock clock)
#pragma warning restore S107
        : ITeamMetricsService
    {
        private readonly DailyCounts dailyCounts = new(clock);
        private readonly ProcessBehaviourCharts processBehaviourCharts = new(clock);
        private readonly CycleTimeSamples cycleTimeSamples = new(clock);
        private const string FeatureWipMetricIdentifier = "FeatureWIP";

        public IEnumerable<Feature> GetCurrentFeaturesInProgressForTeam(Team team, DateTime asOfDate)
        {
            logger.LogDebug("Getting Feature Wip for Team {TeamName} as of {AsOfDate}", team.Name, asOfDate.Date);

            var references = GetInProgressFeatureReferences(team, asOfDate);

            var warnedAbout = caches.Of(team).GetOrCalculate<StoredTwiceWarnings>(team, $"{FeatureWipMetricIdentifier}Warned_{asOfDate:yyyy-MM-dd}", () => new StoredTwiceWarnings(), logger);

            return new InProgressFeatureResolution(featureRepository)
                .Resolve(references, referenceId => warnedAbout.WarnOnce(referenceId, () =>
                    logger.LogWarning("Team {TeamName} works on more than one Feature stored under the reference id {ReferenceId}; showing the first in forecast order", team.Name, referenceId)));
        }

        private sealed class StoredTwiceWarnings
        {
            private readonly HashSet<string> warned = [];

            public void WarnOnce(string referenceId, Action warn)
            {
                lock (warned)
                {
                    if (warned.Add(referenceId))
                    {
                        warn();
                    }
                }
            }
        }

        public IReadOnlyList<string?> GetInProgressFeatureReferences(Team team, DateTime asOfDate)
        {
            return caches.Of(team).GetOrCalculate<IReadOnlyList<string?>>(team, $"{FeatureWipMetricIdentifier}_{asOfDate:yyyy-MM-dd}", () =>
            {
                var references = InProgressFeatureResolution.ReferencesOf(GetWipSnapshotForTeam(team, asOfDate));

                logger.LogDebug("Finished updating Feature Wip for Team {TeamName} as of {AsOfDate} - Found {FeatureWIP} Features in Progress", team.Name, asOfDate.Date, references.Count);

                return references;
            }, logger);
        }

        public IReadOnlyList<Feature> GetFeaturesWithOpenWork(Team team)
            => [.. featureRepository.GetAll().Where(f => f.FeatureWork.Any(fw => fw.TeamId == team.Id && fw.RemainingWorkItems > 0))];

        public ForecastInputCandidatesDto GetForecastInputCandidates(Team team, IReadOnlyCollection<Feature> features)
        {
            logger.LogDebug("Getting Forecast Input Candidates for Team {TeamName}", team.Name);

            var currentWipCount = GetWipSnapshotForTeam(team, clock.TodayAsUtcMidnight).Count();

            var backlogCount = leafUnitItems.CountOfToDoOrInProgress(team);

            var candidates = features
                .Select(f => new FeatureCandidateDto
                {
                    Id = f.Id,
                    Name = f.Name,
                    RemainingWork = f.FeatureWork
                        .Where(fw => fw.TeamId == team.Id)
                        .Sum(fw => fw.RemainingWorkItems)
                })
                .ToList();

            return new ForecastInputCandidatesDto
            {
                CurrentWipCount = currentWipCount,
                BacklogCount = backlogCount,
                Features = candidates
            };
        }

        public Throughput GetThroughputForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitThroughput.Of(team, startDate, endDate);

        public Throughput GetThroughputForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
            => unitThroughput.Of(team, startDate, endDate, mode);

        public Throughput GetBlackoutAwareThroughputForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting)
            => unitThroughput.WithoutBlackoutDays(team, startDate, endDate, mode);

        public ProcessBehaviourChart GetThroughputProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.ThroughputProcessBehaviour(team, startDate, endDate, asOf);

        public ProcessBehaviourChart GetThroughputProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode, DateOnly? asOf = null)
        {
            return caches.Of(team).GetOrCalculate(team, $"ThroughputProcessBehaviour_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_{mode}{MetricsCacheKey.AsOfSuffix(asOf ?? clock.Today)}", () =>
            {
                return processBehaviourCharts.BuildThroughputProcessBehaviourChart(team, startDate, endDate,
                    (s, e) => unitThroughput.FilteredNow(team, s, e, mode), asOf);
            }, logger);
        }

        public ProcessBehaviourChart GetWipProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.WipProcessBehaviour(team, startDate, endDate, asOf);

        public ProcessBehaviourChart GetTotalWorkItemAgeProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.TotalWorkItemAgeProcessBehaviour(team, startDate, endDate, asOf);

        public ProcessBehaviourChart GetCycleTimeProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.CycleTimeProcessBehaviour(team, startDate, endDate, asOf);

        public OutlierVerdict GetCycleTimeOutliers(Team team, DateTime startDate, DateTime endDate, int? definitionId)
            => unitMetrics.CycleTimeOutliers(team, startDate, endDate, definitionId);

        private CycleTimeItemSource<WorkItem> CycleTimeItemsOf(Team team) => new(
            (startDate, endDate) => leafUnitItems.ClosedBetween(team, startDate, endDate).ToList(),
            () => leafUnitItems.InProgressOrDone(team),
            items => leafUnitItems.WithStateChanges(team, items));

        public RunChartData GetStartedItemsForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.StartedItems(team, startDate, endDate);

        public ProcessBehaviourChart GetArrivalsProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.ArrivalsProcessBehaviour(team, startDate, endDate, asOf);

        public RunChartData GetCreatedItemsForTeam(Team team, IEnumerable<string> workItemTypes, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Created Items of type {WorkItemTypes} for Team {TeamName} between {StartDate} and {EndDate}", string.Join(", ", workItemTypes), team.Name, startDate.Date, endDate.Date);

            return caches.Of(team).GetOrCalculate(team, $"CreatedItems_{string.Join("-", workItemTypes)}_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
                         {
                             var includedWorkItems = workItemTypes.Select(itemTypes => itemTypes.ToLowerInvariant()).ToList();

                             var allItemsForTeam = leafUnitItems.All(team);
                             var creationRunChart = dailyCounts.GenerateCreationRunChart(startDate, endDate, allItemsForTeam.Where(item => includedWorkItems.Contains(item.Type.ToLowerInvariant())));

                             var throughput = new RunChartData(creationRunChart);

                             return throughput;
                         }, logger);
        }

        public RunChartData GetWorkInProgressOverTimeForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.WorkInProgressOverTime(team, startDate, endDate);

        public IReadOnlyList<int> GetDailyTotalWorkItemAgeForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.DailyTotalWorkItemAge(team, startDate, endDate);

        public ForecastPredictabilityScore GetMultiItemForecastPredictabilityScoreForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.PredictabilityScore(team, startDate, endDate);

        public ForecastPredictabilityScore GetMultiItemForecastPredictabilityScoreForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
        {
            return caches.Of(team).GetOrCalculate(team, $"ForecastPredictabilityScore_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}_{mode}", () =>
            {
                var throughput = GetBlackoutAwareThroughputForTeam(team, startDate, endDate, mode);
                return PredictabilityForecast.ScoreOf(throughput, forecaster);
            }, logger);
        }

        public IEnumerable<WorkItem> GetClosedItemsForTeam(Team team, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Cycle Time Data for Team {TeamName} between {StartDate} and {EndDate}", team.Name, startDate.Date, endDate.Date);

            var closedItemsInDateRange = leafUnitItems.ClosedBetween(team, startDate, endDate);

            return closedItemsInDateRange.ToList();
        }

        public IEnumerable<PercentileValue> GetCycleTimePercentilesForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.CycleTimePercentiles(team, startDate, endDate);

        public IEnumerable<PercentileValue> GetWorkItemAgePercentilesForTeam(Team team, DateTime endDate)
            => unitMetrics.WorkItemAgePercentiles(team, endDate);

        /// <summary>
        /// The work the risk is measured against: the same selection the cycle-time percentiles read,
        /// so a number on the chart and a number in the dialog cannot come to disagree about which
        /// work counts.
        /// </summary>
        private List<int> ClosedCycleTimesFor(Team team, DateTime startDate, DateTime endDate)
        {
            // Stryker disable once all: admitting a zero would change no answer - an item of age 1 or more is never
            // compared against one, and an age below that has no answer at all - so the guard is unkillable here and
            // still belongs, because dropping it would make this selection differ from the percentiles'.
            return leafUnitItems.ClosedBetween(team, startDate, endDate)
                .Select(i => i.CycleTime(clock.Zone))
                .Where(ct => ct > 0)
                .ToList();
        }

        public IEnumerable<SleRiskDto> GetSleRiskForTeam(Team team)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Getting SLE Risk for Team {TeamName}", team.Name);

            // A team that published no target has made no promise, so no item of theirs can be at
            // risk of breaking one. Answering with a list of blanks would say something different.
            if (team.ServiceLevelExpectationRange <= 0)
            {
                return [];
            }

            // The window is derived here rather than accepted as a parameter. Two callers that must
            // agree about it, and a signature that lets them disagree, is what produced a dialog
            // reading 27% against a board field reading 18 for the same item on the same day.
            var asOfDay = clock.Today;
            var history = teamForecastWindow.DaysOn(asOfDay, team);

            // Every input the answer depends on appears in the key. The target is the one round one
            // had to learn; the as-of day is the one that hides, because on a rolling history the
            // dates already move with the calendar and a key without it is accidentally correct. A
            // team on fixed throughput dates has a constant window and ages that still advance every
            // midnight, so it would be served yesterday's risks until the entry expired.
            var cacheKey = $"SleRisk_{history.StartDate:yyyy-MM-dd}_{history.EndDate:yyyy-MM-dd}_{asOfDay:yyyy-MM-dd}_{team.ServiceLevelExpectationRange}";

            return caches.Of(team).GetOrCalculate(team, cacheKey, () =>
            {
                var cycleTimes = ClosedCycleTimesFor(team, history.StartDate, history.EndDate);

                return GetWipSnapshotForTeam(team, clock.TodayAsUtcMidnight)
                    .Select(item => new { item.ReferenceId, Age = item.AgeOnDay(clock.Zone, asOfDay) })
                    // An item that has not started as of today has no age to ask about, and is left
                    // out rather than given a number - the same filter the age-percentile read uses.
                    .Where(item => item.Age > 0)
                    .Select(item => new SleRiskDto(
                        item.ReferenceId,
                        SleRiskCalculator.For(item.Age, team.ServiceLevelExpectationRange, cycleTimes),
                        SleRiskCalculator.FinishedItemsStillOpenAtThisAge(item.Age, cycleTimes),
                        SleRiskCalculator.FinishedItemsThatWentOnToMiss(item.Age, team.ServiceLevelExpectationRange, cycleTimes)))
                    .ToList();
            }, logger);
        }

        public IReadOnlyList<CycleTimeWorkItem> GetCycleTimeDataForTeam(Team team, DateTime startDate, DateTime endDate, int? definitionId = null)
        {
            logger.LogDebug("Getting Cycle Time Data for Team {TeamName} between {StartDate} and {EndDate}", team.Name, startDate.Date, endDate.Date);

            if (definitionId.HasValue)
            {
                return caches.Of(team).GetOrCalculate(team, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.CycleTimeMeasureSuffix(definitionId)}", () =>
                    cycleTimeSamples.NamedCycleTimePopulation(team, definitionId.Value, startDate, endDate, CycleTimeItemsOf(team))
                        .Select(entry => new CycleTimeWorkItem(entry.Item, [entry.Value]))
                        .ToList(), logger);
            }

            return caches.Of(team).GetOrCalculate(team, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
                ComputeCycleTimeData(team, startDate, endDate), logger);
        }

        public IEnumerable<PercentileValue> GetNamedCycleTimePercentilesForTeam(Team team, DateTime startDate, DateTime endDate, int definitionId)
            => unitMetrics.NamedCycleTimePercentiles(team, startDate, endDate, definitionId);

        private List<CycleTimeWorkItem> ComputeCycleTimeData(Team team, DateTime startDate, DateTime endDate)
        {
            var displayStatesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(team);
            var resolvedDefinitions = NamedCycleTimeCalculator.ResolveValidNamedDefinitions(team, displayStatesInOrder);

            var closedItems = leafUnitItems.ClosedBetween(team, startDate, endDate).ToList();
            var itemsWithTransitions = leafUnitItems.WithStateChanges(team, closedItems);

            return itemsWithTransitions
                .Select(item => new CycleTimeWorkItem(item, NamedCycleTimeCalculator.NamedValuesForItem(item, displayStatesInOrder, resolvedDefinitions, clock.Zone)))
                .ToList();
        }

        public IEnumerable<AgeInStatePercentilesDto> GetAgeInStatePercentilesForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.AgeInStatePercentiles(team, startDate, endDate);

        public CumulativeStateTimeDto GetCumulativeStateTimeForTeam(Team team, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null)
            => unitMetrics.CumulativeStateTime(team, startDate, endDate, itemIds, definitionId);

        public FlowEfficiencyInfoDto GetFlowEfficiencyInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.FlowEfficiency(team, startDate, endDate);

        public CumulativeStateTimeItemsDto GetCumulativeStateTimeItemsForTeam(Team team, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null)
            => unitMetrics.CumulativeStateTimeItems(team, state, startDate, endDate, itemIds);

        public CumulativeStateTimeCandidatesDto GetCumulativeStateTimeCandidatesForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.CumulativeStateTimeCandidates(team, startDate, endDate);

        public EstimationVsCycleTimeResponse GetEstimationVsCycleTimeData(TeamOnItsConnection teamOnItsConnection, DateTime startDate, DateTime endDate)
            => unitMetrics.EstimationVsCycleTime(teamOnItsConnection, startDate, endDate);

        public int GetTotalWorkItemAge(Team team, DateTime endDate)
            => unitMetrics.TotalWorkItemAge(team, endDate);

        public IEnumerable<Feature> GetAllFeaturesForSizeChart(Team team, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting All Features For Size Chart for Team {TeamName} between {StartDate} and {EndDate}", team.Name, startDate.Date, endDate.Date);

            var teamFeatures = featureRepository.FeaturesWithRealWorkForTeam(team.Id, onlyIn: null)
                .Where(f =>
                    f.StateCategory == StateCategories.Done ||
                    f.StateCategory == StateCategories.ToDo ||
                    f.StateCategory == StateCategories.Doing)
                .ToList();

            return ItemSizes.InChartWindow(dailyCounts, teamFeatures, startDate, endDate).ToList();
        }

        public IEnumerable<PercentileValue> GetSizePercentilesForTeam(Team team, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Size Percentiles for Team {TeamName} between {StartDate} and {EndDate}", team.Name, startDate.Date, endDate.Date);

            var doneFeatures = featureRepository.FeaturesWithRealWorkForTeam(team.Id, onlyIn: StateCategories.Done);

            var sizes = dailyCounts.ClosedInDateRange(doneFeatures, startDate, endDate)
                .Select(f => f.SizeFor(team.Id))
                .ToList();

            return sizes.Count == 0 ? [] : StandardPercentiles.BuildPercentiles(sizes);
        }

        public FeatureSizePercentilesInfoDto GetFeatureSizePercentilesInfoForTeam(Team team, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Feature Size Percentiles Info for Team {TeamName} from {StartDate} to {EndDate}", team.Name, startDate.Date, endDate.Date);

            var currentPercentiles = GetSizePercentilesForTeam(team, startDate, endDate).ToList();
            var periodDays = (endDate.Date - startDate.Date).Days + 1;
            var previousEnd = startDate.AddDays(-1);
            var previousStart = startDate.AddDays(-periodDays);
            var previousPercentiles = GetSizePercentilesForTeam(team, previousStart, previousEnd).ToList();

            return PeriodComparison.BuildFeatureSizePercentilesInfoDto(currentPercentiles, previousPercentiles, currentStart: startDate, currentEnd: endDate, previousStart: previousStart, previousEnd: previousEnd);
        }

        public IEnumerable<WorkItem> GetWipSnapshotForTeam(Team team, DateTime endDate)
        {
            logger.LogDebug("Getting WIP snapshot for Team {TeamName} at {EndDate}", team.Name, endDate.Date);

            return caches.Of(team).GetOrCalculate(team, $"WipSnapshot_{endDate:yyyy-MM-dd}", () =>
            {
                var items = leafUnitItems.InProgressOrDone(team);

                var snapshot = dailyCounts.GenerateWorkInProgressByDay(endDate, endDate, items)[0].OfType<WorkItem>().ToList();

                return leafUnitItems.InTheirStateOn(endDate, team, snapshot);
            }
            , logger);
        }

        public IEnumerable<WorkItem> GetBlockedEligibleItemsForTeam(Team team)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Getting blocked-eligible (To Do + In Progress) items for Team {TeamName}", team.Name);

            // Blocked items are those in an open state category (To Do OR Doing) — an item can be
            // stuck in To Do precisely because it is blocked, so it must be eligible. Done/Unknown
            // are excluded. The blocked-rule match itself is applied by the caller via IBlockedItemService.
            return leafUnitItems.ToDoOrInProgress(team);
        }

        public ThroughputInfoDto GetThroughputInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.ThroughputComparison(team, startDate, endDate);

        public ArrivalsInfoDto GetArrivalsInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.ArrivalsComparison(team, startDate, endDate);

        public WipOverviewInfoDto GetWipOverviewInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.WipComparison(team, startDate, endDate);

        public FeaturesWorkedOnInfoDto GetFeaturesWorkedOnInfoForTeam(Team team, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Features Worked On Info for Team {TeamName} from {StartDate} to {EndDate}", team.Name, startDate.Date, endDate.Date);

            return caches.Of(team).GetOrCalculate(team, $"FeaturesWorkedOnInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var currentCount = GetInProgressFeatureReferences(team, endDate).Count;
                var previousCount = GetInProgressFeatureReferences(team, startDate).Count;
                return PeriodComparison.BuildFeaturesWorkedOnInfoDto(currentCount, previousCount, endDate, startDate);
            }, logger);
        }

        public TotalWorkItemAgeInfoDto GetTotalWorkItemAgeInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.TotalWorkItemAgeComparison(team, startDate, endDate);

        public PredictabilityScoreInfoDto GetPredictabilityScoreInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.PredictabilityScoreComparison(team, startDate, endDate);

        public CycleTimePercentilesInfoDto GetCycleTimePercentilesInfoForTeam(Team team, DateTime startDate, DateTime endDate, int? definitionId = null)
            => unitMetrics.CycleTimePercentilesComparison(team, startDate, endDate, definitionId);

        public void InvalidateTeamMetrics(Team team)
        {
            unitMetrics.DropRemembered(team);
        }
    }
}
