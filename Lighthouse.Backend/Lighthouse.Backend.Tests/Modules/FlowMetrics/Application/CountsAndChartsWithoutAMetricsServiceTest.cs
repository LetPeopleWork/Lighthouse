using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Domain;
using static Lighthouse.Backend.Tests.Modules.FlowMetrics.Application.ChartTestData;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The counts per day, the comparisons with the previous period, the percentiles and the Cycle Time samples, each
    /// asked without a metrics service. The instance is in Zurich, where 22:00 UTC on a July day is already midnight
    /// of the next day.
    /// </summary>
    [TestFixture]
    public class CountsAndChartsWithoutAMetricsServiceTest
    {
        private const string ReadyForRelease = "Ready for Release";

        private static readonly int[][] FinishedPerDay = [[1, 3], [2], [4]];

        private static readonly int[] FinishedInTheDates = [1, 2, 3, 4];

        private static readonly int[][] InProgressPerDay = [[1], [2], [2]];

        private static readonly int[] AgePerDay = [1, 1, 2];

        private static readonly (int Percentile, int Value)[] PercentilesOfOneToTwenty = [(50, 10), (70, 14), (85, 17), (95, 19)];

        private readonly DailyCounts counts = new(FirstOfAugust);

        private readonly CycleTimeSamples samples = new(FirstOfAugust);

        [TestCase("GenerateThroughput")]
        [TestCase("GenerateCreationRunChart")]
        [TestCase("GenerateStartedRunChart")]
        public void Items_are_counted_on_the_day_of_the_instance_from_the_first_to_the_last_day_asked_for(string count)
        {
            var items = ItemsAroundMidnight(count);

            var perDay = count == "GenerateThroughput"
                ? counts.GenerateThroughput(Day(27), Day(29), items).ItemsPerDay.Select(day => day.Select(item => item.Id))
                : (count == "GenerateCreationRunChart"
                        ? counts.GenerateCreationRunChart(Day(27), Day(29), items)
                        : counts.GenerateStartedRunChart(Day(27), Day(29), items))
                    .OrderBy(day => day.Key).Select(day => day.Value.Select(item => item.Id));

            Assert.That(perDay.Select(day => day.Order().ToArray()).ToArray(), Is.EqualTo(FinishedPerDay),
                "Items 1 and 3 fall on 27 July, item 2 one minute after midnight on 28 July, item 4 on 29 July; 5 and 6 lie outside.");
        }

        [Test]
        public void Items_closed_in_the_dates_are_told_by_the_day_of_the_instance()
        {
            var closed = counts.ClosedInDateRange(ItemsAroundMidnight("GenerateThroughput"), Day(27), Day(29));

            Assert.That(closed.Select(item => item.Id).Order(), Is.EqualTo(FinishedInTheDates),
                "Item 3 was closed just after midnight on the first day and item 4 just before midnight on the last one.");
        }

        [Test]
        public void Work_in_progress_and_age_per_day_start_and_end_at_midnight_of_the_instance()
        {
            List<WorkItem> items =
            [
                Item(1, started: Utc(26, 22, 1), closed: Utc(27, 22, 1)),
                Item(2, started: Utc(27, 22, 1), closed: Utc(29, 22, 1)),
            ];

            var inProgress = counts.GenerateWorkInProgressByDay(Day(27), Day(29), items);
            var age = counts.GenerateTotalWorkItemAgeByDay(Day(27), Day(29), items);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(inProgress.OrderBy(day => day.Key).Select(day => day.Value.Select(item => item.Id).ToArray()).ToArray(), Is.EqualTo(InProgressPerDay),
                    "Item 1 is in progress on 27 July only, item 2 on 28 and 29 July.");
                Assert.That(age.WorkItemIdsPerDay, Is.EqualTo(InProgressPerDay), "The age of a day is that of the items in progress on it.");
                Assert.That(age.Values, Is.EqualTo(AgePerDay), "Each item is one day old on the day it starts and two on the next.");
            }
        }

        [Test]
        public void A_count_is_compared_with_the_previous_period()
        {
            var throughput = PeriodComparison.BuildThroughputInfoDto(6, 3, 3, Day(27), Day(29), Day(24), Day(26));
            var arrivals = PeriodComparison.BuildArrivalsInfoDto(3, 4, 3, Day(27), Day(29), Day(24), Day(26));
            var inProgress = PeriodComparison.BuildWipOverviewInfoDto(5, 5, Day(29), Day(26));
            var workedOn = PeriodComparison.BuildFeaturesWorkedOnInfoDto(2, 4, Day(29), Day(26));
            var age = PeriodComparison.BuildTotalWorkItemAgeInfoDto(30, 20, Day(29), Day(26));
            var predictability = PeriodComparison.BuildPredictabilityScoreInfoDto(new PeriodScore(0.83, HasThroughput: true), new PeriodScore(0.8, HasThroughput: true), Day(27), Day(29), Day(24), Day(26));

            const string Current = "2026-07-27 – 2026-07-29";
            const string Previous = "2026-07-24 – 2026-07-26";
            using (Assert.EnterMultipleScope())
            {
                Assert.That((throughput.Total, throughput.DailyAverage), Is.EqualTo((6, 2.0)));
                Assert.That(throughput.Comparison, Is.EqualTo(new InfoWidgetComparisonDto("up", "Total Throughput", Current, "6", Previous, "3", "+100.0%", null)));
                Assert.That((arrivals.Total, arrivals.DailyAverage), Is.EqualTo((3, 1.0)));
                Assert.That(arrivals.Comparison, Is.EqualTo(new InfoWidgetComparisonDto("down", "Total Arrivals", Current, "3", Previous, "4", "-25.0%", null)));
                Assert.That(inProgress.Comparison, Is.EqualTo(new InfoWidgetComparisonDto("flat", "WIP", "2026-07-29", "5", "2026-07-26", "5", "+0.0%", null)));
                Assert.That(workedOn.Comparison, Is.EqualTo(new InfoWidgetComparisonDto("down", "Features Being Worked On", "2026-07-29", "2", "2026-07-26", "4", "-50.0%", null)));
                Assert.That(age.Comparison, Is.EqualTo(new InfoWidgetComparisonDto("up", "Total Work Item Age", "2026-07-29", "30", "2026-07-26", "20", "+50.0%", null)));
                Assert.That(predictability.Comparison, Is.EqualTo(new InfoWidgetComparisonDto("flat", "Predictability Score", Current, "83%", Previous, "80%", "+3pp", null)));
            }
        }

        [Test]
        public void A_count_of_zero_in_the_previous_period_gives_no_percentage_change()
        {
            var throughput = PeriodComparison.BuildThroughputInfoDto(6, 0, 3, Day(27), Day(29), Day(24), Day(26)).Comparison;
            var arrivals = PeriodComparison.BuildArrivalsInfoDto(0, 0, 3, Day(27), Day(29), Day(24), Day(26)).Comparison;
            var inProgress = PeriodComparison.BuildWipOverviewInfoDto(5, 0, Day(29), Day(26)).Comparison;

            using (Assert.EnterMultipleScope())
            {
                Assert.That((throughput.Direction, throughput.PercentageDelta), Is.EqualTo(("up", (string?)null)));
                Assert.That((arrivals.Direction, arrivals.PercentageDelta), Is.EqualTo(("flat", (string?)null)));
                Assert.That((inProgress.Direction, inProgress.PercentageDelta), Is.EqualTo(("up", (string?)null)));
            }
        }

        [Test]
        public void Cycle_Time_and_size_percentiles_are_compared_by_their_median()
        {
            var cycleTimes = PeriodComparison.BuildCycleTimePercentilesInfoDto(Percentiles(4, 9), Percentiles(7, 8), Day(27), Day(29), Day(24), Day(26));
            var sizes = PeriodComparison.BuildFeatureSizePercentilesInfoDto(Percentiles(8, 9), Percentiles(5, 13), Day(27), Day(29), Day(24), Day(26));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(cycleTimes.Comparison.Direction, Is.EqualTo("down"), "The median went from 7 to 4 days.");
                Assert.That(cycleTimes.Comparison.DetailRows, Is.EqualTo(new List<TrendDetailRowDto> { new("50th", "4", "7"), new("85th", "9", "8") }));
                Assert.That(sizes.Comparison.Direction, Is.EqualTo("up"), "The median went from 5 to 8 items.");
                Assert.That(sizes.Comparison.DetailRows, Is.EqualTo(new List<TrendDetailRowDto> { new("50th", "8", "5"), new("85th", "9", "13") }));
            }
        }

        [Test]
        public void Percentiles_report_no_trend_when_a_period_is_empty()
        {
            var nothingBefore = PeriodComparison.BuildCycleTimePercentilesInfoDto(Percentiles(4, 9), new List<PercentileValue>(), Day(27), Day(29), Day(24), Day(26));
            var nothingNow = PeriodComparison.BuildCycleTimePercentilesInfoDto(new List<PercentileValue>(), Percentiles(7, 8), Day(27), Day(29), Day(24), Day(26));
            var noSizes = PeriodComparison.BuildFeatureSizePercentilesInfoDto(new List<PercentileValue>(), new List<PercentileValue>(), Day(27), Day(29), Day(24), Day(26));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nothingBefore.Comparison.Direction, Is.EqualTo("none"), "Nothing was closed before, so there is no median to have risen from.");
                Assert.That(nothingBefore.Percentiles.Select(entry => entry.Value), Is.EqualTo(Percentiles(4, 9).Select(entry => entry.Value)));
                Assert.That(nothingNow.Comparison.Direction, Is.EqualTo("none"), "Nothing was closed now, which is not an improvement.");
                Assert.That(noSizes.Comparison.Direction, Is.EqualTo("none"));
            }
        }

        [Test]
        public void The_percentiles_are_the_50th_70th_85th_and_95th()
        {
            List<int> oneToTwentyShuffled = [13, 2, 20, 7, 1, 18, 10, 4, 15, 9, 6, 19, 3, 12, 17, 5, 14, 8, 16, 11];

            IEnumerable<PercentileValue>[] answers =
            [
                StandardPercentiles.BuildPercentiles(oneToTwentyShuffled),
                StandardPercentiles.PercentilesOrNone(oneToTwentyShuffled),
            ];

            Assert.That(answers.Select(answer => answer.Select(entry => (entry.Percentile, entry.Value)).ToArray()), Is.All.EqualTo(PercentilesOfOneToTwenty));
        }

        [Test]
        public void The_outlier_is_the_item_above_the_limit_of_the_baseline()
        {
            List<WorkItem> shown =
            [
                Item(11, started: Utc(13, 9, 0), closed: Utc(20, 9, 0)),
                Item(12, started: Utc(13, 9, 0), closed: Utc(20, 22, 1)),
            ];
            var source = Source((start, _) => start == Day(1) ? BaselineItems() : shown, []);

            var verdict = samples.BuildCycleTimeOutliers(UnitWithBaseline(Day(1), Day(15)), Day(16), Day(22), null, ICycleTimeOutlierDefinition.Default, source);
            var withoutAValidBaseline = samples.BuildCycleTimeOutliers(UnitWithBaseline(Day(1), Day(11)), Day(16), Day(22), null, ICycleTimeOutlierDefinition.Default, source);

            Assert.That(verdict, Is.InstanceOf<OutlierVerdict.Limited>());
            var limited = (OutlierVerdict.Limited)verdict;
            using (Assert.EnterMultipleScope())
            {
                Assert.That(limited.UpperNaturalProcessLimitDays, Is.EqualTo(8.32).Within(0.001));
                Assert.That(limited.OutlierWorkItemIds, Is.EqualTo(new List<int> { 12 }), "Item 11 took 8 days; item 12 was closed just after midnight and took 9.");
                Assert.That(withoutAValidBaseline, Is.InstanceOf<OutlierVerdict.NoLimits>());
            }
        }

        [Test]
        public void A_named_sample_holds_the_items_that_reached_the_end_state_on_a_day_in_the_dates()
        {
            var unit = new Team
            {
                Id = 1,
                Name = "Leaf unit",
                ToDoStates = ["New"],
                DoingStates = ["Analysis", ReadyForRelease],
                DoneStates = ["Done"],
                CycleTimeDefinitions = [new CycleTimeDefinition { Id = 7, Name = "Analysis to Ready", StartState = "Analysis", EndState = ReadyForRelease }],
            };
            List<WorkItem> candidates =
            [
                Reached(1, analysis: Utc(29, 9, 0), ready: Utc(30, 9, 0)),
                Reached(2, analysis: Utc(26, 9, 0), ready: Utc(27, 21, 59)),
                Reached(3, analysis: Utc(20, 22, 1), ready: Utc(27, 22, 1)),
            ];
            var source = Source((_, _) => [], candidates);

            var sample = samples.NamedCycleTimePopulation(unit, 7, Day(28), Day(31), source);
            var daysBetween = samples.NamedCycleTimesBetween(unit, 7, source);
            var unknown = samples.NamedCycleTimePopulation(unit, 99, Day(28), Day(31), source);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sample.Select(entry => (entry.Item.Id, entry.Value.Days)),
                    Is.EqualTo(new List<(int, int)> { (3, 8), (1, 2) }), "Item 2 reached Ready for Release on 27 July on the instance, item 3 on 28 July.");
                Assert.That(daysBetween(Day(28), Day(31)), Is.EqualTo(new List<int> { 8, 2 }));
                Assert.That(daysBetween(Day(27), Day(27)), Is.EqualTo(new List<int> { 2 }));
                Assert.That(unknown, Is.Empty);
            }
        }

        private static List<WorkItem> ItemsAroundMidnight(string count)
        {
            (int Id, DateTime At)[] moments =
            [
                (1, Utc(27, 21, 59)), (2, Utc(27, 22, 1)), (3, Utc(26, 22, 1)),
                (4, Utc(29, 21, 59)), (5, Utc(29, 22, 1)), (6, Utc(26, 21, 59)),
            ];

            return [.. moments.Select(moment => new WorkItem
            {
                Id = moment.Id,
                StateCategory = StateCategories.Done,
                CreatedDate = count == "GenerateCreationRunChart" ? moment.At : null,
                StartedDate = count == "GenerateStartedRunChart" ? moment.At : null,
                ClosedDate = count == "GenerateThroughput" ? moment.At : null,
            })];
        }

        private static WorkItem Reached(int id, DateTime analysis, DateTime ready) => new()
        {
            Id = id,
            State = ReadyForRelease,
            StateCategory = StateCategories.Doing,
            CreatedDate = analysis.AddDays(-1),
            SyncedTransitions =
            [
                new WorkItemStateTransition { WorkItemId = id, FromState = "New", ToState = "Analysis", TransitionedAt = analysis },
                new WorkItemStateTransition { WorkItemId = id, FromState = "Analysis", ToState = ReadyForRelease, TransitionedAt = ready },
            ],
        };

        private static List<PercentileValue> Percentiles(int median, int eightyFifth)
            => [new PercentileValue(50, median), new PercentileValue(85, eightyFifth)];

        private static CycleTimeItemSource<WorkItem> Source(Func<DateTime, DateTime, IReadOnlyCollection<WorkItem>> closedBetween, IReadOnlyCollection<WorkItem> candidates)
            => new(closedBetween, () => candidates, items => [.. items]);
    }
}
