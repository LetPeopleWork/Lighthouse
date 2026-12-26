using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Answers nothing yet: the calculations are still in the services per level, and nothing in the product asks here.
    /// </summary>
    public class UnitMetrics : IUnitMetrics
    {
        private static readonly InfoWidgetComparisonDto NoComparison = new("none", string.Empty, null, null, null, null, null, null);

        public UnitMetrics(
            ILogger<UnitMetrics> logger,
            UnitItems items,
            UnitMetricsCaches caches,
            IUnitThroughput throughput,
            IHowManyForecaster forecaster,
            ILighthouseClock clock,
            ICycleTimeOutlierDefinition? outlierDefinition = null)
        {
        }

        public ProcessBehaviourChart ThroughputProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null) => new();

        public ProcessBehaviourChart ArrivalsProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null) => new();

        public ProcessBehaviourChart WipProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null) => new();

        public ProcessBehaviourChart TotalWorkItemAgeProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null) => new();

        public ProcessBehaviourChart CycleTimeProcessBehaviour(Unit unit, DateTime startDate, DateTime endDate, DateOnly? asOf = null) => new();

        public ThroughputInfoDto ThroughputComparison(Unit unit, DateTime startDate, DateTime endDate) => new(0, 0, NoComparison);

        public RunChartData StartedItems(Unit unit, DateTime startDate, DateTime endDate) => new();

        public ArrivalsInfoDto ArrivalsComparison(Unit unit, DateTime startDate, DateTime endDate) => new(0, 0, NoComparison);

        public RunChartData WorkInProgressOverTime(Unit unit, DateTime startDate, DateTime endDate) => new();

        public WipOverviewInfoDto WipComparison(Unit unit, DateTime startDate, DateTime endDate) => new(0, NoComparison);

        public int TotalWorkItemAge(Unit unit, DateTime endDate) => 0;

        public IReadOnlyList<int> DailyTotalWorkItemAge(Unit unit, DateTime startDate, DateTime endDate) => [];

        public TotalWorkItemAgeInfoDto TotalWorkItemAgeComparison(Unit unit, DateTime startDate, DateTime endDate) => new(0, NoComparison);

        public IEnumerable<PercentileValue> WorkItemAgePercentiles(Unit unit, DateTime endDate) => [];

        public IEnumerable<PercentileValue> CycleTimePercentiles(Unit unit, DateTime startDate, DateTime endDate) => [];

        public IEnumerable<PercentileValue> NamedCycleTimePercentiles(Unit unit, DateTime startDate, DateTime endDate, int definitionId) => [];

        public CycleTimePercentilesInfoDto CycleTimePercentilesComparison(Unit unit, DateTime startDate, DateTime endDate, int? definitionId = null) => new([], NoComparison);

        public OutlierVerdict CycleTimeOutliers(Unit unit, DateTime startDate, DateTime endDate, int? definitionId) => new OutlierVerdict.NoLimits();

        public EstimationVsCycleTimeResponse EstimationVsCycleTime(UnitOnItsConnection unitOnItsConnection, DateTime startDate, DateTime endDate)
            => new(EstimationVsCycleTimeStatus.NoData, new EstimationVsCycleTimeDiagnostics(0, 0, 0, 0), null, false, [], []);

        public IEnumerable<AgeInStatePercentilesDto> AgeInStatePercentiles(Unit unit, DateTime startDate, DateTime endDate) => [];

        public CumulativeStateTimeDto CumulativeStateTime(Unit unit, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null, int? definitionId = null) => new([]);

        public CumulativeStateTimeItemsDto CumulativeStateTimeItems(Unit unit, string state, DateTime startDate, DateTime endDate, IReadOnlyList<int>? itemIds = null) => new(state, []);

        public CumulativeStateTimeCandidatesDto CumulativeStateTimeCandidates(Unit unit, DateTime startDate, DateTime endDate) => new([]);

        public FlowEfficiencyInfoDto FlowEfficiency(Unit unit, DateTime startDate, DateTime endDate) => new(false, false, 0, 0, 0);

        public ForecastPredictabilityScore PredictabilityScore(Unit unit, DateTime startDate, DateTime endDate)
        {
            // A forecast without any run would score 1, which reads as perfectly predictable. One run of zero items scores 0.
            var nothingFinished = new Dictionary<int, int> { [0] = 1 };

            return new ForecastPredictabilityScore(new HowManyForecast(nothingFinished, 0, DateTime.UnixEpoch));
        }

        public PredictabilityScoreInfoDto PredictabilityScoreComparison(Unit unit, DateTime startDate, DateTime endDate) => new(0, NoComparison);

        public void DropRemembered(Unit unit)
        {
            // Nothing is remembered yet, so there is nothing to forget.
        }
    }
}
