using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The flow metrics every unit has, whatever its level. A comparison sets the period next to the one of the same
    /// length right before it, or, for a number of a single day, the last day next to the first.
    /// </summary>
    public interface IUnitMetrics
    {
        ProcessBehaviourChart ThroughputProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ProcessBehaviourChart ArrivalsProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ProcessBehaviourChart WipProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ProcessBehaviourChart TotalWorkItemAgeProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ProcessBehaviourChart CycleTimeProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null);

        ThroughputInfoDto ThroughputComparison(Unit unit, DateTime startDate, DateTime endDate);

        /// <summary>The items started on each day, which are the unit's arrivals.</summary>
        RunChartData StartedItems(Unit unit, DateTime startDate, DateTime endDate);

        ArrivalsInfoDto ArrivalsComparison(Unit unit, DateTime startDate, DateTime endDate);

        RunChartData WorkInProgressOverTime(Unit unit, DateTime startDate, DateTime endDate);

        WipOverviewInfoDto WipComparison(Unit unit, DateTime startDate, DateTime endDate);

        /// <summary>The ages, added up, of the items in progress on the day.</summary>
        int TotalWorkItemAge(Unit unit, DateTime endDate);

        IReadOnlyList<int> DailyTotalWorkItemAge(Unit unit, DateTime startDate, DateTime endDate);

        TotalWorkItemAgeInfoDto TotalWorkItemAgeComparison(Unit unit, DateTime startDate, DateTime endDate);

        IEnumerable<PercentileValue> WorkItemAgePercentiles(Unit unit, DateTime endDate);

        IEnumerable<PercentileValue> CycleTimePercentiles(Unit unit, DateTime startDate, DateTime endDate);

        IEnumerable<PercentileValue> NamedCycleTimePercentiles(Unit unit, DateTime startDate, DateTime endDate, int definitionId);

        CycleTimePercentilesInfoDto CycleTimePercentilesComparison(Unit unit, DateTime startDate, DateTime endDate, int? definitionId = null);

        OutlierVerdict CycleTimeOutliers(Unit unit, DateTime startDate, DateTime endDate, int? definitionId);

        EstimationVsCycleTimeResponse EstimationVsCycleTime(UnitOnItsConnection unitOnItsConnection, DateTime startDate, DateTime endDate);

        IEnumerable<AgeInStatePercentilesDto> AgeInStatePercentiles(Unit unit, DateTime startDate, DateTime endDate);

        CumulativeStateTimeDto CumulativeStateTime(Unit unit, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null);

        CumulativeStateTimeItemsDto CumulativeStateTimeItems(Unit unit, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null);

        /// <summary>The items a reader can narrow the cumulative state time down to.</summary>
        CumulativeStateTimeCandidatesDto CumulativeStateTimeCandidates(Unit unit, DateTime startDate, DateTime endDate);

        FlowEfficiencyInfoDto FlowEfficiency(Unit unit, DateTime startDate, DateTime endDate);

        /// <summary>
        /// Scored on the throughput without blackout days, narrowed by the unit's throughput filter if it has one.
        /// </summary>
        ForecastPredictabilityScore PredictabilityScore(Unit unit, DateTime startDate, DateTime endDate);

        PredictabilityScoreInfoDto PredictabilityScoreComparison(Unit unit, DateTime startDate, DateTime endDate);

        /// <summary>Forgets every remembered metric of this unit, so that the next question is calculated again.</summary>
        void DropRemembered(Unit unit);
    }
}
