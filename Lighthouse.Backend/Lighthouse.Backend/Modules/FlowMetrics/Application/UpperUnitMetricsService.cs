using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class UpperUnitMetricsService(
        IUnitMetrics unitMetrics,
        IUpperUnitItems upperUnitItems,
        IUnitThroughput unitThroughput,
        IUnitSizeMetrics sizeMetrics)
        : IUpperUnitMetricsService
    {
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

        public ProcessBehaviourChart GetFeatureSizeProcessBehaviourChart(Portfolio portfolio, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => sizeMetrics.ProcessBehaviour(portfolio, startDate, endDate, asOf);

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
            => upperUnitItems.InProgressOn(portfolio, asOfDate);

        public IReadOnlyDictionary<int, StateAsOf> GetFeatureStatesAsOf(Portfolio portfolio, IReadOnlyCollection<Feature> features, DateTime asOfDate)
            => upperUnitItems.StatesOn(asOfDate, portfolio, features);

        // To Do counts as well as In Progress: a Feature can sit in To Do because it is blocked.
        public IEnumerable<Feature> GetBlockedEligibleFeaturesForPortfolio(Portfolio portfolio)
            => upperUnitItems.ToDoOrInProgress(portfolio);

        public IEnumerable<PercentileValue> GetCycleTimePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.CycleTimePercentiles(portfolio, startDate, endDate);

        public IEnumerable<PercentileValue> GetWorkItemAgePercentilesForPortfolio(Portfolio portfolio, DateTime endDate)
            => unitMetrics.WorkItemAgePercentiles(portfolio, endDate);

        public IEnumerable<AgeInStatePercentilesDto> GetAgeInStatePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.AgeInStatePercentiles(portfolio, startDate, endDate);

        public CumulativeStateTimeDto GetCumulativeStateTimeForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null)
            => unitMetrics.CumulativeStateTime(portfolio, startDate, endDate, itemIds, definitionId);

        public IReadOnlyList<CycleTimeFeature> GetNamedCycleTimeDataForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int? definitionId = null)
            => upperUnitItems.CycleTimeData(portfolio, startDate, endDate, definitionId);

        public IEnumerable<PercentileValue> GetNamedCycleTimePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate, int definitionId)
            => unitMetrics.NamedCycleTimePercentiles(portfolio, startDate, endDate, definitionId);

        public CumulativeStateTimeItemsDto GetCumulativeStateTimeItemsForPortfolio(Portfolio portfolio, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null)
            => unitMetrics.CumulativeStateTimeItems(portfolio, state, startDate, endDate, itemIds);

        public CumulativeStateTimeCandidatesDto GetCumulativeStateTimeCandidatesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.CumulativeStateTimeCandidates(portfolio, startDate, endDate);

        public IEnumerable<Feature> GetCycleTimeDataForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => upperUnitItems.ClosedBetween(portfolio, startDate, endDate).ToList();

        public IEnumerable<PercentileValue> GetSizePercentilesForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => sizeMetrics.Percentiles(portfolio, startDate, endDate);

        public IEnumerable<Feature> GetAllFeaturesForSizeChart(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => sizeMetrics.ForSizeChart(portfolio, startDate, endDate);

        public EstimationVsCycleTimeResponse GetEstimationVsCycleTimeData(PortfolioOnItsConnection portfolioOnItsConnection, DateTime startDate, DateTime endDate)
            => unitMetrics.EstimationVsCycleTime(portfolioOnItsConnection, startDate, endDate);

        public FeatureSizeEstimationResponse GetFeatureSizeEstimationData(PortfolioOnItsConnection portfolioOnItsConnection, DateTime startDate, DateTime endDate)
            => sizeMetrics.AgainstEstimate(portfolioOnItsConnection, startDate, endDate);

        public int GetTotalWorkItemAge(Portfolio portfolio, DateTime endDate)
            => unitMetrics.TotalWorkItemAge(portfolio, endDate);

        public ThroughputInfoDto GetThroughputInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.ThroughputComparison(portfolio, startDate, endDate);

        public ArrivalsInfoDto GetArrivalsInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => unitMetrics.ArrivalsComparison(portfolio, startDate, endDate);

        public FeatureSizePercentilesInfoDto GetFeatureSizePercentilesInfoForPortfolio(Portfolio portfolio, DateTime startDate, DateTime endDate)
            => sizeMetrics.PercentilesComparison(portfolio, startDate, endDate);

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