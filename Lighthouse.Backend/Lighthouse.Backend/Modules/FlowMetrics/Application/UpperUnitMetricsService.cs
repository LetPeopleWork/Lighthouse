using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class UpperUnitMetricsService(
        ILogger<UpperUnitMetricsService> logger,
        IUnitMetrics unitMetrics,
        UpperUnitItems upperUnitItems,
        UnitMetricsCaches caches,
        IUnitThroughput unitThroughput,
        ILighthouseClock clock,
        ItemSizes itemSizes)
        : IUpperUnitMetricsService
    {
        private readonly DailyCounts dailyCounts = new(clock);
        private readonly ProcessBehaviourCharts processBehaviourCharts = new(clock);
        private readonly CycleTimeSamples cycleTimeSamples = new(clock);

        public Throughput GetThroughputForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitThroughput.Of(portfolio, startDate, endDate);

        public ProcessBehaviourChart GetThroughputProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.ThroughputProcessBehaviour(portfolio, startDate, endDate, asOf);

        public ProcessBehaviourChart GetWipProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.WipProcessBehaviour(portfolio, startDate, endDate, asOf);

        public ProcessBehaviourChart GetTotalWorkItemAgeProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.TotalWorkItemAgeProcessBehaviour(portfolio, startDate, endDate, asOf);

        public ProcessBehaviourChart GetCycleTimeProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.CycleTimeProcessBehaviour(portfolio, startDate, endDate, asOf);

        public OutlierVerdict GetCycleTimeOutliers(Portfolio portfolio, DateTime startDate, DateTime endDate, int? definitionId)
            => unitMetrics.CycleTimeOutliers(portfolio, startDate, endDate, definitionId);

        private CycleTimeItemSource<Feature> CycleTimeItemsOf(Portfolio portfolio) => new(
            (startDate, endDate) => upperUnitItems.ClosedBetween(portfolio, startDate, endDate).ToList(),
            () => upperUnitItems.InProgressOrDone(portfolio),
            upperUnitItems.WithStateChanges);

        public ProcessBehaviourChart GetFeatureSizeProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
        {
            logger.LogDebug("Getting Feature Size Process Behaviour Chart for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return caches.Of(portfolio).GetOrCalculate(portfolio, $"FeatureSizeProcessBehaviourChart_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.AsOfSuffix(asOf ?? clock.Today)}", () =>
             {
                 var baseline = processBehaviourCharts.ResolveBaseline(portfolio, startDate, endDate, asOf);
                 if (!baseline.Validation.IsValid)
                 {
                     return ProcessBehaviourCharts.InvalidBaselineChart(baseline, XAxisKind.DateTime);
                 }

                 var closedInTheBaseline = upperUnitItems.ClosedBetween(portfolio, baseline.Start!.Value, baseline.End!.Value).ToList();
                 var closedInTheWindow = upperUnitItems.ClosedBetween(portfolio, startDate, endDate).ToList();
                 var sizes = itemSizes.OfNow([.. closedInTheBaseline, .. closedInTheWindow]);

                 var baselineItems = ProcessBehaviourCharts.InClosingOrder(closedInTheBaseline.Where(f => sizes[f] > 0)).ToList();

                 var displayItems = ProcessBehaviourCharts.InClosingOrder(closedInTheWindow.Where(f => sizes[f] > 0)).ToList();

                 var baselineValues = baselineItems.Select(f => sizes[f]).ToArray();
                 var displayValues = displayItems.Select(f => sizes[f]).ToArray();

                 if (displayValues.Length == 0)
                 {
                     return new ProcessBehaviourChart
                     {
                         Status = BaselineStatus.InsufficientData,
                         StatusReason = "No closed features with a non-zero size were found in the selected date range.",
                         XAxisKind = XAxisKind.DateTime,
                         Average = 0,
                         UpperNaturalProcessLimit = 0,
                         LowerNaturalProcessLimit = 0,
                         BaselineConfigured = baseline.Configured,
                         DataPoints = [],
                     };
                 }

                 var xmrResult = XmRCalculator.Calculate(baselineValues, displayValues);

                 var dataPoints = new ProcessBehaviourChartDataPoint[displayItems.Count];
                 for (var i = 0; i < displayItems.Count; i++)
                 {
                     var feature = displayItems[i];
                     var xValue = feature.ClosedDate!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ");
                     dataPoints[i] = new ProcessBehaviourChartDataPoint(xValue, sizes[feature], xmrResult.SpecialCauseClassifications[i], [feature.Id]);
                 }

                 return ProcessBehaviourCharts.ReadyChart(baseline, XAxisKind.DateTime, xmrResult, dataPoints);
             }, logger);
        }

        public RunChartData GetFeaturesInProgressOverTimeForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.WorkInProgressOverTime(portfolio, startDate, endDate);

        public IReadOnlyList<int> GetDailyTotalWorkItemAgeForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.DailyTotalWorkItemAge(portfolio, startDate, endDate);

        public RunChartData GetStartedItemsForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.StartedItems(portfolio, startDate, endDate);

        public RunChartData GetArrivalsForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.StartedItems(portfolio, startDate, endDate);

        public ProcessBehaviourChart GetArrivalsProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.ArrivalsProcessBehaviour(portfolio, startDate, endDate, asOf);

        public ForecastPredictabilityScore GetMultiItemForecastPredictabilityScoreForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.PredictabilityScore(portfolio, startDate, endDate);

        public IEnumerable<Feature> GetInProgressFeaturesForPortfolio(Portfolio portfolio, DateTime asOfDate)
        {
            logger.LogDebug("Getting WIP snapshot for Portfolio {PortfolioName} at {EndDate}", portfolio.Name, asOfDate.Date);

            return caches.Of(portfolio).GetOrCalculate(portfolio, $"WipSnapshot_{asOfDate:yyyy-MM-dd}", () =>
            {
                var features = upperUnitItems.InProgressOrDone(portfolio);

                return dailyCounts.GenerateWorkInProgressByDay(asOfDate, asOfDate, features)[0].OfType<Feature>();
            }
            , logger);
        }

        public IReadOnlyDictionary<int, StateAsOf> GetFeatureStatesAsOf(Portfolio portfolio, IReadOnlyCollection<Feature> features, DateTime asOfDate)
            => upperUnitItems.StatesOn(asOfDate, portfolio, features);

        public IEnumerable<Feature> GetBlockedEligibleFeaturesForPortfolio(Portfolio portfolio)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Getting blocked-eligible (To Do + In Progress) features for Portfolio {PortfolioName}", portfolio.Name);

            // Features in an open state category (To Do OR Doing) are eligible to read as blocked — a
            // feature can sit in To Do because it is blocked. Done/Unknown are excluded. The blocked-rule
            // match is applied by the caller via IBlockedItemService.
            return upperUnitItems.ToDoOrInProgress(portfolio);
        }

        public IEnumerable<PercentileValue> GetCycleTimePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.CycleTimePercentiles(portfolio, startDate, endDate);

        public IEnumerable<PercentileValue> GetWorkItemAgePercentilesForPortfolio(Portfolio portfolio, DateTime endDate)
            => unitMetrics.WorkItemAgePercentiles(portfolio, endDate);

        public IEnumerable<AgeInStatePercentilesDto> GetAgeInStatePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.AgeInStatePercentiles(portfolio, startDate, endDate);

        public CumulativeStateTimeDto GetCumulativeStateTimeForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null)
            => unitMetrics.CumulativeStateTime(portfolio, startDate, endDate, itemIds, definitionId);

        public IReadOnlyList<CycleTimeFeature> GetNamedCycleTimeDataForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int? definitionId = null)
        {
            logger.LogDebug("Getting Named Cycle Time Data for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            if (definitionId.HasValue)
            {
                return caches.Of(portfolio).GetOrCalculate(portfolio, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}{MetricsCacheKey.CycleTimeMeasureSuffix(definitionId)}", () =>
                    cycleTimeSamples.NamedCycleTimePopulation(portfolio, definitionId.Value, startDate, endDate, CycleTimeItemsOf(portfolio))
                        .Select(entry => new CycleTimeFeature(entry.Item, [entry.Value]))
                        .ToList(), logger);
            }

            return caches.Of(portfolio).GetOrCalculate(portfolio, $"CycleTimeData_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
                ComputeNamedCycleTimeData(portfolio, startDate, endDate), logger);
        }

        private List<CycleTimeFeature> ComputeNamedCycleTimeData(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            var displayStatesInOrder = NamedCycleTimeCalculator.DisplayStatesInOrder(portfolio);
            var resolvedDefinitions = NamedCycleTimeCalculator.ResolveValidNamedDefinitions(portfolio, displayStatesInOrder);

            var closedFeatures = upperUnitItems.ClosedBetween(portfolio, startDate, endDate).ToList();
            var itemsWithTransitions = upperUnitItems.WithStateChanges(closedFeatures);
            var namedByItemId = itemsWithTransitions.ToDictionary(
                item => item.Id,
                item => (IReadOnlyList<NamedCycleTimeValue>)NamedCycleTimeCalculator.NamedValuesForItem(item, displayStatesInOrder, resolvedDefinitions, clock.Zone));

            return closedFeatures
                .Select(feature => new CycleTimeFeature(
                    feature,
                    namedByItemId.TryGetValue(feature.Id, out var named) ? named : []))
                .ToList();
        }

        public IEnumerable<PercentileValue> GetNamedCycleTimePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int definitionId)
            => unitMetrics.NamedCycleTimePercentiles(portfolio, startDate, endDate, definitionId);

        public CumulativeStateTimeItemsDto GetCumulativeStateTimeItemsForPortfolio(Portfolio portfolio, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null)
            => unitMetrics.CumulativeStateTimeItems(portfolio, state, startDate, endDate, itemIds);

        public CumulativeStateTimeCandidatesDto GetCumulativeStateTimeCandidatesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.CumulativeStateTimeCandidates(portfolio, startDate, endDate);

        public IEnumerable<Feature> GetCycleTimeDataForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Cycle Time Data for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return upperUnitItems.ClosedBetween(portfolio, startDate, endDate).ToList();
        }

        public IEnumerable<PercentileValue> GetSizePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Size Percentiles for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return caches.Of(portfolio).GetOrCalculate(portfolio, $"SizePercentiles_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var closedFeaturesInDateRange = upperUnitItems.ClosedBetween(portfolio, startDate, endDate).ToList();
                var sizeOfEach = itemSizes.OfNow(closedFeaturesInDateRange);
                var sizes = closedFeaturesInDateRange.Select(f => sizeOfEach[f]).Where(s => s > 0).ToList();

                if (sizes.Count == 0)
                {
                    return Enumerable.Empty<PercentileValue>();
                }

                return
                [
                    new PercentileValue(50, PercentileCalculator.CalculatePercentile(sizes, 50)),
                    new PercentileValue(70, PercentileCalculator.CalculatePercentile(sizes, 70)),
                    new PercentileValue(85, PercentileCalculator.CalculatePercentile(sizes, 85)),
                    new PercentileValue(95, PercentileCalculator.CalculatePercentile(sizes, 95))
                ];
            }, logger);
        }

        public IEnumerable<Feature> GetAllFeaturesForSizeChart(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting All Features For Size Chart for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            var allFeatures = upperUnitItems.ToDoInProgressOrDone(portfolio);

            return ItemSizes.InChartWindow(dailyCounts, allFeatures, startDate, endDate).ToList();
        }

        public EstimationVsCycleTimeResponse GetEstimationVsCycleTimeData(PortfolioOnItsConnection portfolioOnItsConnection, DateTime startDate, DateTime endDate)
            => unitMetrics.EstimationVsCycleTime(portfolioOnItsConnection, startDate, endDate);

        public FeatureSizeEstimationResponse GetFeatureSizeEstimationData(PortfolioOnItsConnection portfolioOnItsConnection, DateTime startDate, DateTime endDate)
        {
            var portfolio = portfolioOnItsConnection.Portfolio;
            logger.LogDebug("Getting Feature Size Estimation Data for Portfolio {PortfolioName} between {StartDate} and {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            var allFeatures = GetAllFeaturesForSizeChart(portfolio, startDate, endDate);
            return EstimationCharts.BuildFeatureSizeEstimationResponse(portfolioOnItsConnection, allFeatures);
        }

        public int GetTotalWorkItemAge(Portfolio portfolio, DateTime endDate)
            => unitMetrics.TotalWorkItemAge(portfolio, endDate);

        public ThroughputInfoDto GetThroughputInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.ThroughputComparison(portfolio, startDate, endDate);

        public ArrivalsInfoDto GetArrivalsInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.ArrivalsComparison(portfolio, startDate, endDate);

        public FeatureSizePercentilesInfoDto GetFeatureSizePercentilesInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
        {
            logger.LogDebug("Getting Feature Size Percentiles Info for Portfolio {PortfolioName} from {StartDate} to {EndDate}", portfolio.Name, startDate.Date, endDate.Date);

            return caches.Of(portfolio).GetOrCalculate(portfolio, $"FeatureSizePercentilesInfo_{startDate:yyyy-MM-dd}_{endDate:yyyy-MM-dd}", () =>
            {
                var currentPercentiles = GetSizePercentilesForPortfolio(portfolio, startDate, endDate).ToList();
                var periodDays = (endDate.Date - startDate.Date).Days + 1;
                var previousEnd = startDate.AddDays(-1);
                var previousStart = startDate.AddDays(-periodDays);
                var previousPercentiles = GetSizePercentilesForPortfolio(portfolio, previousStart, previousEnd).ToList();

                return PeriodComparison.BuildFeatureSizePercentilesInfoDto(currentPercentiles, previousPercentiles, currentStart: startDate, currentEnd: endDate, previousStart: previousStart, previousEnd: previousEnd);
            }, logger);
        }

        public WipOverviewInfoDto GetWipOverviewInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.WipComparison(portfolio, startDate, endDate);

        public TotalWorkItemAgeInfoDto GetTotalWorkItemAgeInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.TotalWorkItemAgeComparison(portfolio, startDate, endDate);

        public PredictabilityScoreInfoDto GetPredictabilityScoreInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.PredictabilityScoreComparison(portfolio, startDate, endDate);

        public CycleTimePercentilesInfoDto GetCycleTimePercentilesInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int? definitionId = null)
            => unitMetrics.CycleTimePercentilesComparison(portfolio, startDate, endDate, definitionId);

        public FlowEfficiencyInfoDto GetFlowEfficiencyInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.FlowEfficiency(portfolio, startDate, endDate);

        public void InvalidateUnitMetrics(Portfolio portfolio)
        {
            unitMetrics.DropRemembered(portfolio);
        }
    }
}