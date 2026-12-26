using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Persistence;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class ProcessBehaviorSnapshotWriter : IProcessBehaviorSnapshotWriter
    {
        // The same 90 days the portfolio metrics page always opens on, so a recorded day's limits are
        // the ones a reader sees there.
        private const int PortfolioLookbackDays = 90;

        // TeamMetricsView falls back to a 30-day range when the team pins fixed throughput dates,
        // because a fixed past window is not an as-of-today window.
        private const int FixedDatesTeamLookbackDays = 30;

        private readonly ITeamMetricsService teamMetricsService;
        private readonly IUpperUnitMetricsService upperUnitMetricsService;
        private readonly IProcessBehaviorSnapshotRepository snapshotRepository;
        private readonly ITeamForecastWindow teamForecastWindow;
        private readonly ILighthouseClock clock;

        public ProcessBehaviorSnapshotWriter(
            ITeamMetricsService teamMetricsService,
            IUpperUnitMetricsService upperUnitMetricsService,
            IProcessBehaviorSnapshotRepository snapshotRepository,
            ITeamForecastWindow teamForecastWindow,
            ILighthouseClock clock)
        {
            this.teamMetricsService = teamMetricsService;
            this.upperUnitMetricsService = upperUnitMetricsService;
            this.snapshotRepository = snapshotRepository;
            this.teamForecastWindow = teamForecastWindow;
            this.clock = clock;
        }

        // Five families for a team, six for a portfolio. The asymmetry is structural, not a filter:
        // Feature Size describes how big a portfolio's items are, and there is no team-side read
        // method to call for it. Dropping a line here is a silent capability loss, so the recorder
        // tests assert the exact family SET each scope produces.
        public IReadOnlyList<ProcessBehaviorFamilyReader> FamiliesFor(Unit unit)
        {
            return [];
        }

        public IReadOnlyList<ProcessBehaviorFamilyReader> FamiliesFor(Team team)
        {
            var lookbackDays = LookbackDaysFor(team);

            return
            [
                new(ProcessBehaviorMetricType.Throughput, lookbackDays, (startDate, endDate, asOf) => teamMetricsService.GetThroughputProcessBehaviourChart(team, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.WorkItemAge, lookbackDays, (startDate, endDate, asOf) => teamMetricsService.GetTotalWorkItemAgeProcessBehaviourChart(team, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.Wip, lookbackDays, (startDate, endDate, asOf) => teamMetricsService.GetWipProcessBehaviourChart(team, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.CycleTime, lookbackDays, (startDate, endDate, asOf) => teamMetricsService.GetCycleTimeProcessBehaviourChart(team, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.Arrivals, lookbackDays, (startDate, endDate, asOf) => teamMetricsService.GetArrivalsProcessBehaviourChart(team, startDate, endDate, asOf)),
            ];
        }

        public IReadOnlyList<ProcessBehaviorFamilyReader> FamiliesFor(Portfolio portfolio)
        {
            return
            [
                new(ProcessBehaviorMetricType.Throughput, PortfolioLookbackDays, (startDate, endDate, asOf) => upperUnitMetricsService.GetThroughputProcessBehaviourChart(portfolio, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.WorkItemAge, PortfolioLookbackDays, (startDate, endDate, asOf) => upperUnitMetricsService.GetTotalWorkItemAgeProcessBehaviourChart(portfolio, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.Wip, PortfolioLookbackDays, (startDate, endDate, asOf) => upperUnitMetricsService.GetWipProcessBehaviourChart(portfolio, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.CycleTime, PortfolioLookbackDays, (startDate, endDate, asOf) => upperUnitMetricsService.GetCycleTimeProcessBehaviourChart(portfolio, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.Arrivals, PortfolioLookbackDays, (startDate, endDate, asOf) => upperUnitMetricsService.GetArrivalsProcessBehaviourChart(portfolio, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.FeatureSize, PortfolioLookbackDays, (startDate, endDate, asOf) => upperUnitMetricsService.GetFeatureSizeProcessBehaviourChart(portfolio, startDate, endDate, asOf)),
            ];
        }

        public void RecordToday(UnitId owner, ProcessBehaviorFamilyReader family)
        {
            // The day comes from the clock rather than from reducing an instant here: an instant reduced
            // without the instance's time zone lands on the wrong day around midnight.
            var day = clock.Today;

            WriteUnlessTheChartHasNoProcessToShow(
                owner, family, day, clock.TodayAsUtcMidnight,
                StoredRow(owner, family.MetricType, day));
        }

        public void FillDayIfAbsent(UnitId owner, ProcessBehaviorFamilyReader family, DateOnly day)
        {
            // A day that already carries limits was measured while that day was current, against the
            // data as it stood then. Recomputing it now would replace what was observed with a guess
            // assembled from what the tracker reports today, which is the worse of the two answers.
            if (StoredRow(owner, family.MetricType, day) != null)
            {
                return;
            }

            WriteUnlessTheChartHasNoProcessToShow(
                owner, family, day, InstanceCalendar.AsUtcMidnight(day), stored: null, asOf: day);
        }

        public Task SaveFilledDay()
        {
            return LostRaceTolerantSave.SaveAsync(snapshotRepository.Save, IsAlreadyStored);
        }

        private bool IsAlreadyStored(object refusedEntity)
        {
            return refusedEntity is ProcessBehaviorSnapshot row &&
                   StoredRow(row.Owner, row.MetricType, row.RecordedAt) != null;
        }

        // Both the day written as it happens and a day worked out afterwards pass through here, so the
        // two cannot disagree about which days are worth a row.
        private void WriteUnlessTheChartHasNoProcessToShow(
            UnitId owner,
            ProcessBehaviorFamilyReader family,
            DateOnly day,
            DateTime windowEnd,
            ProcessBehaviorSnapshot? stored,
            DateOnly? asOf = null)
        {
            var chart = family.ReadChart(windowEnd.AddDays(-family.LookbackDays), windowEnd, asOf);

            // Honesty gate: ProcessBehaviourChart.NotReady returns Average = UNPL = LNPL = 0.
            // Persisting that triple would draw three flat lines pinned at zero — a process the
            // owner never had. An absent row is the honest empty state.
            if (chart.Status != BaselineStatus.Ready)
            {
                return;
            }

            // A Ready chart can still carry a fully collapsed band: XmRCalculator.Calculate returns
            // Average = UNPL = LNPL = 0 for an empty or all-zero baseline, and every chart builder
            // still stamps Status = Ready for it. Persisting that triple has the same effect as
            // persisting NotReady, so it is refused here too. LowerNaturalProcessLimit is
            // deliberately NOT part of the predicate — the calculator clamps a negative lower limit
            // to zero for zero-bounded data, so a real, busy process routinely reports Lnpl == 0.
            if (chart.Average == 0 && chart.UpperNaturalProcessLimit == 0)
            {
                return;
            }

            if (stored == null)
            {
                snapshotRepository.Add(NewRow(owner, family.MetricType, day, chart));
                return;
            }

            Apply(chart, stored);
        }

        private int LookbackDaysFor(Team team)
        {
            // Only the SPAN of the rolling window is wanted, never its position on the calendar: every
            // day's window is placed to end on that day, which is one of the days the window covers.
            return teamForecastWindow.RollingDaysOf(team) is { } rollingDays ? rollingDays - 1 : FixedDatesTeamLookbackDays;
        }

        private ProcessBehaviorSnapshot? StoredRow(
            UnitId owner, ProcessBehaviorMetricType metricType, DateOnly day)
        {
            return snapshotRepository.GetOnDate(owner.Number, StoredUnitKind.OwnerTypeOf(owner), metricType, day);
        }

        private static ProcessBehaviorSnapshot NewRow(
            UnitId owner, ProcessBehaviorMetricType metricType, DateOnly day,
            ProcessBehaviourChart chart)
        {
            var row = new ProcessBehaviorSnapshot
            {
                MetricType = metricType,
                RecordedAt = day,
            };

            row.StoreUnder(owner);
            Apply(chart, row);

            return row;
        }

        private static void Apply(ProcessBehaviourChart chart, ProcessBehaviorSnapshot row)
        {
            row.Unpl = chart.UpperNaturalProcessLimit;
            row.Average = chart.Average;
            row.Lnpl = chart.LowerNaturalProcessLimit;
        }
    }
}
