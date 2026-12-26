using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Persistence;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class ProcessBehaviorSnapshotWriter : IProcessBehaviorSnapshotWriter
    {
        // The same 90 days the metrics page of an upper unit always opens on, so a recorded day's limits are
        // the ones a reader sees there.
        private const int UpperUnitLookbackDays = 90;

        // TeamMetricsView falls back to a 30-day range when the leaf unit pins fixed throughput dates,
        // because a fixed past window is not an as-of-today window.
        private const int FixedDatesLeafUnitLookbackDays = 30;

        private readonly IUnitMetrics unitMetrics;
        private readonly IUnitSizeMetrics sizeMetrics;
        private readonly IProcessBehaviorSnapshotRepository snapshotRepository;
        private readonly ITeamForecastWindow teamForecastWindow;
        private readonly ILighthouseClock clock;

        public ProcessBehaviorSnapshotWriter(
            IUnitMetrics unitMetrics,
            IUnitSizeMetrics sizeMetrics,
            IProcessBehaviorSnapshotRepository snapshotRepository,
            ITeamForecastWindow teamForecastWindow,
            ILighthouseClock clock)
        {
            this.unitMetrics = unitMetrics;
            this.sizeMetrics = sizeMetrics;
            this.snapshotRepository = snapshotRepository;
            this.teamForecastWindow = teamForecastWindow;
            this.clock = clock;
        }

        // Five families for a leaf unit, six for an upper unit. The asymmetry is structural, not a filter:
        // Feature Size describes how big an upper unit's items are, and there is no chart of it to read for
        // a leaf unit. Dropping a line here is a silent capability loss, so the tests assert the exact
        // family set each level produces.
        public IReadOnlyList<ProcessBehaviorFamilyReader> FamiliesFor(Unit unit)
        {
            var lookbackDays = unit is Team leafUnit ? LookbackDaysFor(leafUnit) : UpperUnitLookbackDays;

            List<ProcessBehaviorFamilyReader> families =
            [
                new(ProcessBehaviorMetricType.Throughput, lookbackDays, (startDate, endDate, asOf) => unitMetrics.ThroughputProcessBehaviour(unit, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.WorkItemAge, lookbackDays, (startDate, endDate, asOf) => unitMetrics.TotalWorkItemAgeProcessBehaviour(unit, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.Wip, lookbackDays, (startDate, endDate, asOf) => unitMetrics.WipProcessBehaviour(unit, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.CycleTime, lookbackDays, (startDate, endDate, asOf) => unitMetrics.CycleTimeProcessBehaviour(unit, startDate, endDate, asOf)),
                new(ProcessBehaviorMetricType.Arrivals, lookbackDays, (startDate, endDate, asOf) => unitMetrics.ArrivalsProcessBehaviour(unit, startDate, endDate, asOf)),
            ];

            if (unit is Portfolio upperUnit)
            {
                families.Add(new(ProcessBehaviorMetricType.FeatureSize, lookbackDays, (startDate, endDate, asOf) => sizeMetrics.ProcessBehaviour(upperUnit, startDate, endDate, asOf)));
            }

            return families;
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

        private int LookbackDaysFor(Team leafUnit)
        {
            // Only the SPAN of the rolling window is wanted, never its position on the calendar: every
            // day's window is placed to end on that day, which is one of the days the window covers.
            return teamForecastWindow.RollingDaysOf(leafUnit) is { } rollingDays ? rollingDays - 1 : FixedDatesLeafUnitLookbackDays;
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
