using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    public interface ITeamMetricsService
    {
        IReadOnlyList<CycleTimeWorkItem> GetCycleTimeDataForTeam(Team team, DateTime startDate, DateTime endDate, int? definitionId = null);

        IEnumerable<PercentileValue> GetNamedCycleTimePercentilesForTeam(Team team, DateTime startDate, DateTime endDate, int definitionId);

        RunChartData GetCurrentThroughputForTeamForecast(Team team, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting);

        ForecastThroughputStatus GetForecastThroughputStatus(Team team, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting);

        /// <summary>
        /// The forecast throughput over the window and under the stored filter rules the caller owns, the window placed on
        /// the instance's calendar day.
        /// </summary>
        ForecastThroughputStatus GetForecastThroughputStatus(Team team, Func<DateOnly, ThroughputSettings> windowOn, string? forecastFilterRuleSetJson, ThroughputFilterMode mode);

        ProcessBehaviourChart GetThroughputProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ProcessBehaviourChart GetThroughputProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode, DateOnly? asOf = null);

        ProcessBehaviourChart GetWipProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ProcessBehaviourChart GetTotalWorkItemAgeProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ProcessBehaviourChart GetCycleTimeProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        OutlierVerdict GetCycleTimeOutliers(Team team, DateTime startDate, DateTime endDate, int? definitionId);

        RunChartData GetThroughputForTeam(Team team, DateTime startDate, DateTime endDate);

        RunChartData GetThroughputForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode);

        RunChartData GetBlackoutAwareThroughputForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting);

        RunChartData GetStartedItemsForTeam(Team team, DateTime startDate, DateTime endDate);

        ProcessBehaviourChart GetArrivalsProcessBehaviourChart(Team team, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        RunChartData GetCreatedItemsForTeam(Team team, IEnumerable<string> workItemTypes, DateTime startDate, DateTime endDate);

        RunChartData GetWorkInProgressOverTimeForTeam(Team team, DateTime startDate, DateTime endDate);

        ForecastPredictabilityScore GetMultiItemForecastPredictabilityScoreForTeam(Team team, DateTime startDate, DateTime endDate);

        ForecastPredictabilityScore GetMultiItemForecastPredictabilityScoreForTeam(Team team, DateTime startDate, DateTime endDate, ThroughputFilterMode mode);

        IEnumerable<Feature> GetCurrentFeaturesInProgressForTeam(Team team, DateTime asOfDate);

        /// <summary>
        /// The parent reference of each distinct piece of work the Team has in progress on the day, from the same
        /// per-Team, per-day cache the Features in progress are read through, so both answer alike.
        /// </summary>
        IReadOnlyList<string?> GetInProgressFeatureReferences(Team team, DateTime asOfDate);

        IEnumerable<Feature> GetAllFeaturesForSizeChart(Team team, DateTime startDate, DateTime endDate);

        IEnumerable<PercentileValue> GetSizePercentilesForTeam(Team team, DateTime startDate, DateTime endDate);

        FeatureSizePercentilesInfoDto GetFeatureSizePercentilesInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        IEnumerable<WorkItem> GetWipSnapshotForTeam(Team team, DateTime endDate);

        IEnumerable<WorkItem> GetBlockedEligibleItemsForTeam(Team team);

        ThroughputInfoDto GetThroughputInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        ArrivalsInfoDto GetArrivalsInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        ForecastInputCandidatesDto GetForecastInputCandidates(Team team);

        IEnumerable<WorkItem> GetClosedItemsForTeam(Team team, DateTime startDate, DateTime endDate);

        IEnumerable<PercentileValue> GetCycleTimePercentilesForTeam(Team team, DateTime startDate, DateTime endDate);

        IEnumerable<PercentileValue> GetWorkItemAgePercentilesForTeam(Team team, DateTime endDate);

        IEnumerable<AgeInStatePercentilesDto> GetAgeInStatePercentilesForTeam(Team team, DateTime startDate, DateTime endDate);

        IEnumerable<SleRiskDto> GetSleRiskForTeam(Team team);

        CumulativeStateTimeDto GetCumulativeStateTimeForTeam(Team team, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null);

        CumulativeStateTimeItemsDto GetCumulativeStateTimeItemsForTeam(Team team, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null);

        CumulativeStateTimeCandidatesDto GetCumulativeStateTimeCandidatesForTeam(Team team, DateTime startDate, DateTime endDate);

        EstimationVsCycleTimeResponse GetEstimationVsCycleTimeData(TeamOnItsConnection teamOnItsConnection, DateTime startDate, DateTime endDate);

        int GetTotalWorkItemAge(Team team, DateTime endDate);

        /// <summary>The total age of the Work Items in progress on each day, as the Metrics tab's Total Work Item Age chart reads it.</summary>
        IReadOnlyList<int> GetDailyTotalWorkItemAgeForTeam(Team team, DateTime startDate, DateTime endDate);

        WipOverviewInfoDto GetWipOverviewInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        FeaturesWorkedOnInfoDto GetFeaturesWorkedOnInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        TotalWorkItemAgeInfoDto GetTotalWorkItemAgeInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        PredictabilityScoreInfoDto GetPredictabilityScoreInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        CycleTimePercentilesInfoDto GetCycleTimePercentilesInfoForTeam(Team team, DateTime startDate, DateTime endDate, int? definitionId = null);

        FlowEfficiencyInfoDto GetFlowEfficiencyInfoForTeam(Team team, DateTime startDate, DateTime endDate);

        void InvalidateTeamMetrics(Team team);

        Task UpdateTeamMetrics(Team team);
    }
}
