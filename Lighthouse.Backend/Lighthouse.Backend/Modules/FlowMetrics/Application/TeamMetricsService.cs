using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class TeamMetricsService(
        IUnitMetrics unitMetrics,
        ILeafUnitItems leafUnitItems,
        IUnitThroughput unitThroughput,
        IUnitSizeMetrics sizeMetrics,
        ISleRisk sleRisk,
        IWorkOnFeatures workOnFeatures,
        ILeafUnitCreatedItems createdItems)
        : ITeamMetricsService
    {
        public IEnumerable<Feature> GetCurrentFeaturesInProgressForTeam(Team team, DateTime asOfDate)
            => workOnFeatures.InProgress(team, asOfDate);

        public IReadOnlyList<string?> GetInProgressFeatureReferences(Team team, DateTime asOfDate)
            => workOnFeatures.InProgressReferences(team, asOfDate);

        public IReadOnlyList<Feature> GetFeaturesWithOpenWork(Team team)
            => workOnFeatures.WithOpenWork(team);

        public ForecastInputCandidatesDto GetForecastInputCandidates(Team team, IReadOnlyCollection<Feature> features)
            => workOnFeatures.ForecastInputCandidates(team, features);

        public Throughput GetThroughputForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitThroughput.Of(team, startDate, endDate);

        public Throughput GetThroughputForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode)
            => unitThroughput.Of(team, startDate, endDate, mode);

        public Throughput GetBlackoutAwareThroughputForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting)
            => unitThroughput.WithoutBlackoutDays(team, startDate, endDate, mode);

        public ProcessBehaviourChart GetThroughputProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.ThroughputProcessBehaviour(team, startDate, endDate, asOf);

        public ProcessBehaviourChart GetWipProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.WipProcessBehaviour(team, startDate, endDate, asOf);

        public ProcessBehaviourChart GetTotalWorkItemAgeProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.TotalWorkItemAgeProcessBehaviour(team, startDate, endDate, asOf);

        public ProcessBehaviourChart GetCycleTimeProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.CycleTimeProcessBehaviour(team, startDate, endDate, asOf);

        public OutlierVerdict GetCycleTimeOutliers(Team team, DateTime startDate, DateTime endDate, int? definitionId)
            => unitMetrics.CycleTimeOutliers(team, startDate, endDate, definitionId);

        public RunChartData GetStartedItemsForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.StartedItems(team, startDate, endDate);

        public ProcessBehaviourChart GetArrivalsProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null)
            => unitMetrics.ArrivalsProcessBehaviour(team, startDate, endDate, asOf);

        public RunChartData GetCreatedItemsForTeam(Team team, IEnumerable<string> workItemTypes, DateTime startDate, DateTime endDate)
            => createdItems.Of(team, workItemTypes, startDate, endDate);

        public RunChartData GetWorkInProgressOverTimeForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.WorkInProgressOverTime(team, startDate, endDate);

        public IReadOnlyList<int> GetDailyTotalWorkItemAgeForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.DailyTotalWorkItemAge(team, startDate, endDate);

        public ForecastPredictabilityScore GetMultiItemForecastPredictabilityScoreForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.PredictabilityScore(team, startDate, endDate);

        public IEnumerable<WorkItem> GetClosedItemsForTeam(Team team, DateTime startDate, DateTime endDate)
            => leafUnitItems.ClosedBetween(team, startDate, endDate).ToList();

        public IEnumerable<PercentileValue> GetCycleTimePercentilesForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.CycleTimePercentiles(team, startDate, endDate);

        public IEnumerable<PercentileValue> GetWorkItemAgePercentilesForTeam(Team team, DateTime endDate)
            => unitMetrics.WorkItemAgePercentiles(team, endDate);

        public IEnumerable<SleRiskDto> GetSleRiskForTeam(Team team)
            => sleRisk.Of(team);

        public IReadOnlyList<CycleTimeWorkItem> GetCycleTimeDataForTeam(Team team, DateTime startDate, DateTime endDate, int? definitionId = null)
            => leafUnitItems.CycleTimeData(team, startDate, endDate, definitionId);

        public IEnumerable<PercentileValue> GetNamedCycleTimePercentilesForTeam(Team team, DateTime startDate, DateTime endDate, int definitionId)
            => unitMetrics.NamedCycleTimePercentiles(team, startDate, endDate, definitionId);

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
            => sizeMetrics.ForSizeChart(team, startDate, endDate);

        public IEnumerable<PercentileValue> GetSizePercentilesForTeam(Team team, DateTime startDate, DateTime endDate)
            => sizeMetrics.Percentiles(team, startDate, endDate);

        public FeatureSizePercentilesInfoDto GetFeatureSizePercentilesInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => sizeMetrics.PercentilesComparison(team, startDate, endDate);

        public IEnumerable<WorkItem> GetWipSnapshotForTeam(Team team, DateTime endDate)
            => leafUnitItems.InProgressOn(team, endDate);

        // To Do counts as well as In Progress: an item can be stuck in To Do precisely because it is blocked.
        public IEnumerable<WorkItem> GetBlockedEligibleItemsForTeam(Team team)
            => leafUnitItems.ToDoOrInProgress(team);

        public ThroughputInfoDto GetThroughputInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.ThroughputComparison(team, startDate, endDate);

        public ArrivalsInfoDto GetArrivalsInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.ArrivalsComparison(team, startDate, endDate);

        public WipOverviewInfoDto GetWipOverviewInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => unitMetrics.WipComparison(team, startDate, endDate);

        public FeaturesWorkedOnInfoDto GetFeaturesWorkedOnInfoForTeam(Team team, DateTime startDate, DateTime endDate)
            => workOnFeatures.Comparison(team, startDate, endDate);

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
