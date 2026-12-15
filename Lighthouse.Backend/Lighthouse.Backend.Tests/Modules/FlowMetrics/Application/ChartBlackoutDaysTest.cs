using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// A reader opening the run charts and the process behaviour charts of a leaf unit or an upper unit
    /// sees the same blackout days marked on every one of them. The marking is one capability, asked
    /// for a date range, and it does not depend on which kind of unit the chart belongs to.
    /// </summary>
    public class ChartBlackoutDaysTest
    {
        private static readonly DateTime December1 = new(2026, 12, 1);

        private static readonly DateTime December31 = new(2026, 12, 31);

        private static readonly BlackoutPeriod ChristmasBreak = new(new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), "Christmas break");

        private static readonly int[] ChristmasBreakIndices = [23, 24, 25];

        [Test]
        public void MarkDecember24To26AsBlackoutDays_WhenAReaderAsksForAllOfDecemberWithAChristmasBreak()
        {
            var port = BlackoutPortFor(December1, December31, ChristmasBreak);

            var indices = port.DayIndices(December1, December31);

            Assert.That(indices, Is.EqualTo(ChristmasBreakIndices),
                "WHAT: the days marked as blackout for 2026-12-01 to 2026-12-31 with a break 2026-12-24 to 2026-12-26 were not 23, 24 and 25. " +
                "WHY: run charts must show the same blackout days as before, counted from the first day of the range as day 0. " +
                "HOW: ask the blackout calendar for the range and number each covered day from the range start.");
        }

        [Test]
        public void MarkTheSameDaysOnAProcessBehaviourChart_WhenAReaderAsksForAllOfDecemberWithAChristmasBreak()
        {
            var port = BlackoutPortFor(December1, December31, ChristmasBreak);
            var chart = ADailyChart(December1, December31);

            var annotated = port.Annotate(chart, December1, December31);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(MarkedDayIndices(annotated), Is.EqualTo(ChristmasBreakIndices),
                "WHAT: the process behaviour chart for 2026-12-01 to 2026-12-31 did not mark exactly 2026-12-24 to 2026-12-26 as blackout. " +
                "WHY: the run chart and the process behaviour chart of one unit must agree on which days are blackout days. " +
                "HOW: mark every data point whose date a blackout period covers, and no other.");
                Assert.That(annotated.Average, Is.EqualTo(chart.Average), "Marking blackout days must not change the chart's average.");
                Assert.That(annotated.DataPoints, Has.Length.EqualTo(chart.DataPoints.Length), "Marking blackout days must not add or drop data points.");
            }
        }

        [Test]
        public void MarkNoDayOnAnyChart_WhenNoBlackoutPeriodTouchesTheRange()
        {
            var port = BlackoutPortFor(December1, December31);
            var chart = ADailyChart(December1, December31);

            var indices = port.DayIndices(December1, December31);
            var annotated = port.Annotate(chart, December1, December31);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(indices, Is.Empty, "A range with no blackout period must mark no day on a run chart.");
                Assert.That(MarkedDayIndices(annotated), Is.Empty, "A range with no blackout period must mark no day on a process behaviour chart.");
            }
        }

        /// <summary>
        /// For any range and any set of periods, the marked days are exactly the days of the range a period covers,
        /// in ascending order, and the process behaviour chart marks the same days. Cases are generated from a fixed
        /// seed per case, so a failure names the seed that replays it.
        /// </summary>
        [Test]
        public void MarkExactlyTheDaysACoveringPeriodReaches_WhenAnyRangeMeetsAnySetOfPeriods()
        {
            const int cases = 160;

            for (var seed = 1; seed <= cases; seed++)
            {
                var random = new Random(seed);
                var dayCount = random.Next(1, 401);
                var start = December1.AddDays(random.Next(-200, 200));
                var end = start.AddDays(dayCount - 1);
                var periods = PeriodsAround(random, seed % 4, start, dayCount);
                var port = BlackoutPortFor(start, end, [.. periods]);
                var expected = DaysCoveredByAPeriod(start, dayCount, periods);

                var indices = port.DayIndices(start, end);
                var marked = MarkedDayIndices(port.Annotate(ADailyChart(start, end), start, end));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(indices, Is.EqualTo(expected), $"Run chart days differ for seed {seed} ({dayCount} days from {start:yyyy-MM-dd}, {periods.Count} periods).");
                    Assert.That(marked, Is.EqualTo(expected), $"Process behaviour chart days differ for seed {seed} ({dayCount} days from {start:yyyy-MM-dd}, {periods.Count} periods).");
                }
            }
        }

        private static List<BlackoutPeriod> PeriodsAround(Random random, int kind, DateTime start, int dayCount)
        {
            var periods = new List<BlackoutPeriod>();

            if (kind == 0)
            {
                return periods;
            }

            if (kind == 1)
            {
                var daysBefore = random.Next(1, 30);
                periods.Add(PeriodFrom(start.AddDays(-daysBefore), daysBefore + random.Next(1, 20)));
            }

            if (kind == 2)
            {
                periods.Add(PeriodFrom(start.AddDays(dayCount - 1 - random.Next(0, 10)), random.Next(11, 40)));
            }

            for (var extra = random.Next(0, 5 - periods.Count + 1); extra > 0; extra--)
            {
                periods.Add(PeriodFrom(start.AddDays(random.Next(-60, dayCount + 60)), random.Next(1, 60)));
            }

            return periods;
        }

        private static BlackoutPeriod PeriodFrom(DateTime first, int lengthInDays)
        {
            var start = DateOnly.FromDateTime(first);
            return new BlackoutPeriod(start, start.AddDays(lengthInDays - 1), "generated");
        }

        private static int[] DaysCoveredByAPeriod(DateTime start, int dayCount, IReadOnlyList<BlackoutPeriod> periods)
        {
            var covered = new List<int>();

            for (var day = 0; day < dayCount; day++)
            {
                var date = DateOnly.FromDateTime(start.AddDays(day));

                if (periods.Any(period => period.Start <= date && date <= period.End))
                {
                    covered.Add(day);
                }
            }

            return [.. covered];
        }

        private static ProcessBehaviourChart ADailyChart(DateTime start, DateTime end)
        {
            var points = Enumerable.Range(0, (end.Date - start.Date).Days + 1)
                .Select(day => new ProcessBehaviourChartDataPoint(start.AddDays(day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), 2, [], []))
                .ToArray();

            return new ProcessBehaviourChart { Status = BaselineStatus.Ready, XAxisKind = XAxisKind.Date, Average = 2, DataPoints = points };
        }

        private static int[] MarkedDayIndices(ProcessBehaviourChart chart)
        {
            return [.. chart.DataPoints.Select((point, index) => (point, index)).Where(entry => entry.point.IsBlackout).Select(entry => entry.index)];
        }

        private static BlackoutPort BlackoutPortFor(DateTime start, DateTime end, params BlackoutPeriod[] periods)
        {
            var calendar = new Mock<IBlackoutPeriodService>();
            calendar.Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);
            calendar.Setup(s => s.GetEffectiveBlackoutDays(start, end)).Returns(periods);

            return BlackoutPort.Over(calendar.Object);
        }

        /// <summary>
        /// Reaches the blackout capability through its interface, found by name, so that a capability that is not there yet
        /// fails the assertion about what a reader sees instead of failing the build of the whole test project.
        /// </summary>
        private sealed class BlackoutPort
        {
            private const string PortTypeName = "Lighthouse.Backend.Modules.FlowMetrics.Application.IChartBlackoutDays";

            private readonly Type portType;

            private readonly object instance;

            private BlackoutPort(Type portType, object instance)
            {
                this.portType = portType;
                this.instance = instance;
            }

            public static BlackoutPort Over(IBlackoutPeriodService calendar)
            {
                var portType = typeof(Team).Assembly.GetType(PortTypeName);

                if (portType == null)
                {
                    Assert.Fail(
                        $"WHAT: the blackout capability {PortTypeName} does not exist. " +
                        "WHY: blackout days must be marked by one capability that both unit kinds and every chart use, not by copies in each controller. " +
                        "HOW: add IChartBlackoutDays with DayIndices(start, end) and Annotate(chart, start, end), implemented over the blackout calendar.");
                }

                var implementation = typeof(Team).Assembly.GetTypes().FirstOrDefault(type => type.IsClass && !type.IsAbstract && portType!.IsAssignableFrom(type));

                if (implementation == null)
                {
                    Assert.Fail($"WHAT: nothing implements {PortTypeName}. WHY: charts ask it for their blackout days. HOW: add a class over the blackout calendar that implements it.");
                }

                return new BlackoutPort(portType!, Activator.CreateInstance(implementation!, calendar)!);
            }

            public int[] DayIndices(DateTime start, DateTime end)
            {
                return (int[])Invoke(nameof(DayIndices), start, end)!;
            }

            public ProcessBehaviourChart Annotate(ProcessBehaviourChart chart, DateTime start, DateTime end)
            {
                return (ProcessBehaviourChart)Invoke(nameof(Annotate), chart, start, end)!;
            }

            private object? Invoke(string name, params object[] arguments)
            {
                var method = portType.GetMethod(name, [.. arguments.Select(argument => argument.GetType())]);

                if (method == null)
                {
                    Assert.Fail($"WHAT: the blackout capability interface has no {name} for these arguments. WHY: charts ask it for their blackout days. HOW: add {name} taking the same arguments.");
                }

                return method!.Invoke(instance, arguments);
            }
        }
    }
}
