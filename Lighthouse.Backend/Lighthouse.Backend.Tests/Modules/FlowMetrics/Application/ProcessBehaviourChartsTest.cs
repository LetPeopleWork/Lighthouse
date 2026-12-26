using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Tests.TestDoubles;
using static Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.ChartTestData;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    [TestFixture]
    public class ProcessBehaviourChartsTest
    {
        private static readonly string[] ShownChartPoints =
        [
            "2026-07-20|1||101",
            "2026-07-21|9|LargeChange|201,202,203,204,205,206,207,208,209",
            "2026-07-22|0||",
        ];

        private static readonly string[] CycleTimeChartPoints =
        [
            "2026-07-20T09:00:00Z|20|LargeChange|32",
            "2026-07-27T22:01:00Z|2||31",
        ];

        private readonly ProcessBehaviourCharts charts = new(FirstOfAugust);

        [Test]
        public void A_process_behaviour_chart_of_daily_values_is_judged_against_the_baseline()
        {
            var unit = UnitWithBaseline(Day(1), Day(15));
            var baselineDays = Enumerable.Range(0, 15).Select(day => ItemsNumbered(1000 + (day * 10), day % 2 == 0 ? 2 : 4)).ToList();
            List<List<WorkItemBase>> shownDays = [ItemsNumbered(101, 1), ItemsNumbered(201, 9), []];
            Func<DateTime, DateTime, Throughput> throughput = (start, _) => new Throughput([.. start == Day(1) ? baselineDays : shownDays]);
            Func<DateTime, DateTime, RunChartData> runChart = (start, _) => new RunChartData((start == Day(1) ? baselineDays : shownDays).Index().ToDictionary(day => day.Index, day => day.Item));
            Func<DateTime, DateTime, (int[] Values, int[][] WorkItemIdsPerDay)> ages = (start, _) =>
            {
                var days = start == Day(1) ? baselineDays : shownDays;
                return ([.. days.Select(day => day.Count)], [.. days.Select(day => day.Select(item => item.Id).ToArray())]);
            };

            ProcessBehaviourChart[] judged =
            [
                charts.BuildThroughputProcessBehaviourChart(unit, Day(20), Day(22), throughput),
                charts.BuildDailyRunChartProcessBehaviourChart(unit, Day(20), Day(22), runChart),
                charts.BuildTotalWorkItemAgeProcessBehaviourChart(unit, Day(20), Day(22), ages),
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (var chart in judged)
                {
                    Assert.That((chart.Status, chart.XAxisKind, chart.BaselineConfigured), Is.EqualTo((BaselineStatus.Ready, XAxisKind.Date, true)));
                    Assert.That((chart.Average, chart.UpperNaturalProcessLimit, chart.LowerNaturalProcessLimit), Is.EqualTo((3, 8, 0)));
                    Assert.That(Points(chart), Is.EqualTo(ShownChartPoints));
                }
            }
        }

        [Test]
        public void The_Cycle_Time_process_behaviour_chart_counts_days_of_the_instance_in_closing_order()
        {
            var shown = new List<WorkItemBase>
            {
                Item(31, started: Utc(27, 21, 59), closed: Utc(27, 22, 1)),
                Item(32, started: Utc(1, 9, 0), closed: Utc(20, 9, 0)),
                new WorkItem { Id = 33, StateCategory = StateCategories.Doing, StartedDate = Utc(1, 9, 0) },
            };
            Func<DateTime, DateTime, IEnumerable<WorkItemBase>> closed = (start, _) => start == Day(1) ? BaselineItems() : shown;

            var chart = charts.BuildCycleTimeProcessBehaviourChart(UnitWithBaseline(Day(1), Day(15)), Day(16), Day(31), closed);

            using (Assert.EnterMultipleScope())
            {
                Assert.That((chart.Status, chart.XAxisKind), Is.EqualTo((BaselineStatus.Ready, XAxisKind.DateTime)));
                Assert.That((chart.Average, chart.UpperNaturalProcessLimit), Is.EqualTo((3, 8)));
                Assert.That(Points(chart), Is.EqualTo(CycleTimeChartPoints), "Item 31 was started before midnight and closed after it, which is two days.");
            }
        }

        [Test]
        public void A_baseline_that_is_not_valid_gives_a_chart_with_its_reason_and_no_points()
        {
            var unit = UnitWithBaseline(Day(1), Day(11));
            var days = new List<List<WorkItemBase>> { ItemsNumbered(1, 2) };
            Func<DateTime, DateTime, Throughput> throughput = (_, _) => new Throughput([.. days]);
            Func<DateTime, DateTime, RunChartData> runChart = (_, _) => new RunChartData(new Dictionary<int, List<WorkItemBase>> { [0] = days[0] });
            Func<DateTime, DateTime, (int[] Values, int[][] WorkItemIdsPerDay)> ages = (_, _) => ([2], [[1, 2]]);
            Func<DateTime, DateTime, IEnumerable<WorkItemBase>> closed = (_, _) => BaselineItems();
            (Func<ProcessBehaviourChart> Ask, XAxisKind Axis)[] asked =
            [
                (() => charts.BuildThroughputProcessBehaviourChart(unit, Day(20), Day(22), throughput), XAxisKind.Date),
                (() => charts.BuildDailyRunChartProcessBehaviourChart(unit, Day(20), Day(22), runChart), XAxisKind.Date),
                (() => charts.BuildTotalWorkItemAgeProcessBehaviourChart(unit, Day(20), Day(22), ages), XAxisKind.Date),
                (() => charts.BuildCycleTimeProcessBehaviourChart(unit, Day(20), Day(22), closed), XAxisKind.DateTime),
            ];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (ask, axis) in asked)
                {
                    var chart = ask();

                    Assert.That((chart.Status, chart.StatusReason, chart.XAxisKind), Is.EqualTo((BaselineStatus.BaselineInvalid, "Baseline must be at least 14 days. Current: 10 days.", axis)));
                    Assert.That(chart.BaselineConfigured, Is.True);
                    Assert.That(chart.DataPoints, Is.Empty, "A baseline that is not valid must not be ignored.");
                }
            }
        }

        [Test]
        public void A_baseline_is_judged_as_of_the_day_of_the_instance_or_the_day_asked_about()
        {
            var justAfterMidnightInZurich = new FakeLighthouseClock(new DateTimeOffset(2026, 7, 27, 22, 30, 0, TimeSpan.Zero), Zurich);
            var onThatDay = new ProcessBehaviourCharts(justAfterMidnightInZurich);
            Func<DateTime, DateTime, Throughput> throughput = (_, _) => new Throughput([ItemsNumbered(1, 2)]);

            var endingTomorrow = onThatDay.BuildThroughputProcessBehaviourChart(UnitWithBaseline(Day(10), Day(29)), Day(28), Day(28), throughput);
            var endingLater = onThatDay.BuildThroughputProcessBehaviourChart(UnitWithBaseline(Day(10), Day(30)), Day(28), Day(28), throughput);
            var askedAboutAnEarlierDay = charts.BuildThroughputProcessBehaviourChart(UnitWithBaseline(Day(1), Day(15)), Day(28), Day(28), throughput, new DateOnly(2026, 7, 10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(endingTomorrow.Status, Is.EqualTo(BaselineStatus.Ready), "It is 28 July on the instance, so a baseline may end on 29 July.");
                Assert.That(endingLater.StatusReason, Is.EqualTo("Baseline end date must not be in the future."));
                Assert.That(askedAboutAnEarlierDay.StatusReason, Is.EqualTo("Baseline end date must not be in the future."), "On 10 July the baseline had not ended yet.");
            }
        }

        private static List<WorkItemBase> ItemsNumbered(int first, int count)
            => [.. Enumerable.Range(first, count).Select(id => new WorkItem { Id = id })];

        private static IEnumerable<string> Points(ProcessBehaviourChart chart)
            => chart.DataPoints.Select(point => $"{point.XValue}|{point.YValue}|{string.Join(',', point.SpecialCauses)}|{string.Join(',', point.WorkItemIds)}");
    }
}
