using System.Collections;
using System.Reflection;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// The counts per day, the comparisons with the previous period, the process behaviour charts, the Cycle Time
    /// samples and the estimation charts, each asked without a metrics service. The instance is in Zurich, where
    /// 22:00 UTC on a July day is already midnight of the next day.
    /// </summary>
    [TestFixture]
    public class CountsAndChartsWithoutAMetricsServiceTest
    {
        private const string ReadyForRelease = "Ready for Release";

        private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        private static readonly FakeLighthouseClock FirstOfAugust = new(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero), Zurich);

        private static readonly int[][] FinishedPerDay = [[1, 3], [2], [4]];

        private static readonly int[] FinishedInTheDates = [1, 2, 3, 4];

        private static readonly int[][] InProgressPerDay = [[1], [2], [2]];

        private static readonly int[] AgePerDay = [1, 1, 2];

        private static readonly int[] TwoFourTwoFour = [2, 4, 2, 4];

        private static readonly (int Percentile, int Value)[] PercentilesOfOneToTwenty = [(50, 10), (70, 14), (85, 17), (95, 19)];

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

        [TestCase("GenerateThroughput")]
        [TestCase("GenerateCreationRunChart")]
        [TestCase("GenerateStartedRunChart")]
        public void Items_are_counted_on_the_day_of_the_instance_from_the_first_to_the_last_day_asked_for(string count)
        {
            var items = ItemsAroundMidnight(count);

            var perDay = count == "GenerateThroughput"
                ? Ask<Throughput>("DailyCounts", count, FirstOfAugust, Day(27), Day(29), items).ItemsPerDay.Select(day => day.Select(item => item.Id))
                : Ask<Dictionary<int, List<WorkItemBase>>>("DailyCounts", count, FirstOfAugust, Day(27), Day(29), items)
                    .OrderBy(day => day.Key).Select(day => day.Value.Select(item => item.Id));

            Assert.That(perDay.Select(day => day.Order().ToArray()).ToArray(), Is.EqualTo(FinishedPerDay),
                "Items 1 and 3 fall on 27 July, item 2 one minute after midnight on 28 July, item 4 on 29 July; 5 and 6 lie outside.");
        }

        [Test]
        public void Items_closed_in_the_dates_are_told_by_the_day_of_the_instance()
        {
            var closed = Ask<IEnumerable<WorkItem>>("DailyCounts", "ClosedInDateRange", FirstOfAugust, ItemsAroundMidnight("GenerateThroughput"), Day(27), Day(29));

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

            var inProgress = Ask<Dictionary<int, List<WorkItemBase>>>("DailyCounts", "GenerateWorkInProgressByDay", FirstOfAugust, Day(27), Day(29), items);
            var age = Ask<(int[] Values, int[][] WorkItemIdsPerDay)>("DailyCounts", null, FirstOfAugust, Day(27), Day(29), items);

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
            var throughput = Ask<ThroughputInfoDto>("PeriodComparison", null, null, 6, 3, 3, Day(27), Day(29), Day(24), Day(26));
            var arrivals = Ask<ArrivalsInfoDto>("PeriodComparison", null, null, 3, 4, 3, Day(27), Day(29), Day(24), Day(26));
            var inProgress = Ask<WipOverviewInfoDto>("PeriodComparison", null, null, 5, 5, Day(29), Day(26));
            var workedOn = Ask<FeaturesWorkedOnInfoDto>("PeriodComparison", null, null, 2, 4, Day(29), Day(26));
            var age = Ask<TotalWorkItemAgeInfoDto>("PeriodComparison", null, null, 30, 20, Day(29), Day(26));
            var predictability = Ask<PredictabilityScoreInfoDto>("PeriodComparison", null, null, 0.83, 0.8, Day(27), Day(29), Day(24), Day(26));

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
            var throughput = Ask<ThroughputInfoDto>("PeriodComparison", null, null, 6, 0, 3, Day(27), Day(29), Day(24), Day(26)).Comparison;
            var arrivals = Ask<ArrivalsInfoDto>("PeriodComparison", null, null, 0, 0, 3, Day(27), Day(29), Day(24), Day(26)).Comparison;
            var inProgress = Ask<WipOverviewInfoDto>("PeriodComparison", null, null, 5, 0, Day(29), Day(26)).Comparison;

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
            var cycleTimes = Ask<CycleTimePercentilesInfoDto>("PeriodComparison", null, null, Percentiles(4, 9), Percentiles(7, 8), Day(27), Day(29), Day(24), Day(26));
            var sizes = Ask<FeatureSizePercentilesInfoDto>("PeriodComparison", null, null, Percentiles(8, 9), Percentiles(5, 13), Day(27), Day(29), Day(24), Day(26));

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
            var nothingBefore = Ask<CycleTimePercentilesInfoDto>("PeriodComparison", null, null, Percentiles(4, 9), new List<PercentileValue>(), Day(27), Day(29), Day(24), Day(26));
            var nothingNow = Ask<CycleTimePercentilesInfoDto>("PeriodComparison", null, null, new List<PercentileValue>(), Percentiles(7, 8), Day(27), Day(29), Day(24), Day(26));
            var noSizes = Ask<FeatureSizePercentilesInfoDto>("PeriodComparison", null, null, new List<PercentileValue>(), new List<PercentileValue>(), Day(27), Day(29), Day(24), Day(26));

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

            var answers = Answers<IEnumerable<PercentileValue>>("StandardPercentiles", null, null, oneToTwentyShuffled);

            Assert.That(answers.Select(answer => answer.Select(entry => (entry.Percentile, entry.Value)).ToArray()), Is.All.EqualTo(PercentilesOfOneToTwenty));
        }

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

            var charts = new[] { throughput, runChart, (Delegate)ages }
                .Select(values => Ask<ProcessBehaviourChart>("ProcessBehaviourCharts", null, FirstOfAugust, unit, Day(20), Day(22), values));

            using (Assert.EnterMultipleScope())
            {
                foreach (var chart in charts)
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

            var chart = Ask<ProcessBehaviourChart>("ProcessBehaviourCharts", null, FirstOfAugust, UnitWithBaseline(Day(1), Day(15)), Day(16), Day(31), closed);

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
            (Delegate Values, XAxisKind Axis)[] asked = [(throughput, XAxisKind.Date), (runChart, XAxisKind.Date), (ages, XAxisKind.Date), (closed, XAxisKind.DateTime)];

            using (Assert.EnterMultipleScope())
            {
                foreach (var (values, axis) in asked)
                {
                    var chart = Ask<ProcessBehaviourChart>("ProcessBehaviourCharts", null, FirstOfAugust, unit, Day(20), Day(22), values);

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
            Func<DateTime, DateTime, Throughput> throughput = (_, _) => new Throughput([ItemsNumbered(1, 2)]);

            var endingTomorrow = Ask<ProcessBehaviourChart>("ProcessBehaviourCharts", null, justAfterMidnightInZurich, UnitWithBaseline(Day(10), Day(29)), Day(28), Day(28), throughput);
            var endingLater = Ask<ProcessBehaviourChart>("ProcessBehaviourCharts", null, justAfterMidnightInZurich, UnitWithBaseline(Day(10), Day(30)), Day(28), Day(28), throughput);
            var askedAboutAnEarlierDay = Ask<ProcessBehaviourChart>("ProcessBehaviourCharts", null, FirstOfAugust, UnitWithBaseline(Day(1), Day(15)), Day(28), Day(28), throughput, new DateOnly(2026, 7, 10));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(endingTomorrow.Status, Is.EqualTo(BaselineStatus.Ready), "It is 28 July on the instance, so a baseline may end on 29 July.");
                Assert.That(endingLater.StatusReason, Is.EqualTo("Baseline end date must not be in the future."));
                Assert.That(askedAboutAnEarlierDay.StatusReason, Is.EqualTo("Baseline end date must not be in the future."), "On 10 July the baseline had not ended yet.");
            }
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

            var verdict = Ask<OutlierVerdict>("CycleTimeSamples", null, FirstOfAugust, UnitWithBaseline(Day(1), Day(15)), Day(16), Day(22), ICycleTimeOutlierDefinition.Default, source);
            var withoutAValidBaseline = Ask<OutlierVerdict>("CycleTimeSamples", null, FirstOfAugust, UnitWithBaseline(Day(1), Day(11)), Day(16), Day(22), ICycleTimeOutlierDefinition.Default, source);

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

            var sample = Ask<IEnumerable>("CycleTimeSamples", null, FirstOfAugust, unit, 7, Day(28), Day(31), source);
            var daysBetween = Ask<Func<DateTime, DateTime, List<int>>>("CycleTimeSamples", null, FirstOfAugust, unit, 7, source);
            var unknown = Ask<IEnumerable>("CycleTimeSamples", null, FirstOfAugust, unit, 99, Day(28), Day(31), source);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sample.Cast<object>().Select(entry => (Read<WorkItem>(entry, "Item").Id, Read<NamedCycleTimeValue>(entry, "Value").Days)),
                    Is.EqualTo(new List<(int, int)> { (3, 8), (1, 2) }), "Item 2 reached Ready for Release on 27 July on the instance, item 3 on 28 July.");
                Assert.That(daysBetween(Day(28), Day(31)), Is.EqualTo(new List<int> { 8, 2 }));
                Assert.That(daysBetween(Day(27), Day(27)), Is.EqualTo(new List<int> { 2 }));
                Assert.That(unknown.Cast<object>(), Is.Empty);
            }
        }

        [Test]
        public void The_estimation_charts_place_each_estimate_on_its_own_item()
        {
            var unit = new Team { Id = 1, Name = "Leaf unit", WorkTrackingSystemConnectionId = 7 };
            unit.OwnEstimation(new EstimationBundle(5, "points", false, []));
            var paired = new TeamOnItsConnection(unit, new WorkTrackingSystemConnection { Id = 7 });
            List<WorkItemBase> items =
            [
                Estimated("3", Item(1, started: Utc(27, 21, 59), closed: Utc(27, 22, 1))),
                Estimated("3", Item(2, started: Utc(20, 9, 0), closed: Utc(21, 9, 0))),
                Estimated("8", Item(3, started: Utc(1, 9, 0), closed: Utc(5, 9, 0))),
                Estimated("large", Item(4, started: Utc(1, 9, 0), closed: Utc(5, 9, 0))),
            ];

            var againstCycleTime = Ask<EstimationVsCycleTimeResponse>("EstimationCharts", null, FirstOfAugust, paired, items);
            var sizes = Ask<FeatureSizeEstimationResponse>("EstimationCharts", null, FirstOfAugust, paired, items);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(againstCycleTime.DataPoints.Select(point => $"{string.Join(',', point.WorkItemIds)}|{point.EstimationNumericValue}|{point.EstimationDisplayValue}|{point.CycleTime}"),
                    Is.EquivalentTo(new List<string> { "1,2|3|3|2", "3|8|8|5" }));
                Assert.That(againstCycleTime.Diagnostics, Is.EqualTo(new EstimationVsCycleTimeDiagnostics(4, 3, 0, 1)));
                Assert.That((againstCycleTime.Status, againstCycleTime.EstimationUnit), Is.EqualTo((EstimationVsCycleTimeStatus.Ready, "points")));
                Assert.That(sizes.FeatureEstimations.Select(point => (point.FeatureId, point.EstimationNumericValue, point.EstimationDisplayValue)),
                    Is.EqualTo(new List<(int, double, string)> { (1, 3, "3"), (2, 3, "3"), (3, 8, "8") }));
            }
        }

        private static DateTime Day(int july) => new(2026, 7, july, 0, 0, 0, DateTimeKind.Utc);

        private static DateTime Utc(int july, int hour, int minute) => new(2026, 7, july, hour, minute, 0, DateTimeKind.Utc);

        private static WorkItem Item(int id, DateTime started, DateTime closed)
            => new() { Id = id, StateCategory = StateCategories.Done, CreatedDate = started, StartedDate = started, ClosedDate = closed };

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

        private static List<WorkItemBase> ItemsNumbered(int first, int count)
            => [.. Enumerable.Range(first, count).Select(id => new WorkItem { Id = id })];

        private static List<WorkItem> BaselineItems()
            => [.. TwoFourTwoFour.Select((days, index) => Item(index + 1, started: Utc((5 * index) + 6 - days, 9, 0), closed: Utc((5 * index) + 5, 9, 0)))];

        private static Team UnitWithBaseline(DateTime start, DateTime end) => new()
        {
            Id = 1,
            Name = "Leaf unit",
            DoneItemsCutoffDays = 0,
            ProcessBehaviourChartBaselineStartDate = start,
            ProcessBehaviourChartBaselineEndDate = end,
        };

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

        private static WorkItem Estimated(string estimate, WorkItem item)
        {
            item.AdditionalFieldValues[5] = estimate;
            return item;
        }

        private static List<PercentileValue> Percentiles(int median, int eightyFifth)
            => [new PercentileValue(50, median), new PercentileValue(85, eightyFifth)];

        private static IEnumerable<string> Points(ProcessBehaviourChart chart)
            => chart.DataPoints.Select(point => $"{point.XValue}|{point.YValue}|{string.Join(',', point.SpecialCauses)}|{string.Join(',', point.WorkItemIds)}");

        // The classes are found by name and their methods by what they take and return, so that a missing one is a
        // failed check that says what is missing instead of a test project that does not compile. A method name is
        // given only where two methods take and return the same.
        private const string ApplicationNamespace = "Lighthouse.Backend.Modules.FlowMetrics.Application";

        private const string DomainNamespace = "Lighthouse.Backend.Modules.FlowMetrics.Domain";

        private static TAnswer Ask<TAnswer>(string className, string? method, ILighthouseClock? clock, params object[] arguments)
        {
            var answers = Answers<TAnswer>(className, method, clock, arguments);

            return answers.Count == 1
                ? answers[0]
                : throw new AssertionException($"{className} has {answers.Count} public methods that take what was handed over and return a {typeof(TAnswer).Name}; which one answers is not clear.");
        }

        private static List<TAnswer> Answers<TAnswer>(string className, string? method, ILighthouseClock? clock, params object[] arguments)
        {
            var type = TypeNamed(className);
            var answers = new List<TAnswer>();
            foreach (var declared in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (method is not null && declared.Name != method)
                {
                    continue;
                }

                var candidate = declared.IsGenericMethodDefinition ? declared.MakeGenericMethod(typeof(WorkItem)) : declared;
                if (typeof(TAnswer).IsAssignableFrom(candidate.ReturnType) && Bind(candidate.GetParameters(), arguments) is { } bound)
                {
                    answers.Add((TAnswer)candidate.Invoke(candidate.IsStatic ? null : Built(type, clock), bound)!);
                }
            }

            return answers.Count > 0
                ? answers
                : throw new AssertionException($"{className} has no public method{(method is null ? string.Empty : $" {method}")} that takes {string.Join(", ", arguments.Select(argument => argument.GetType().Name))} and returns a {typeof(TAnswer).Name}. Move that rule there from the base class of the metrics services.");
        }

        private static object?[]? Bind(ParameterInfo[] parameters, object[] arguments)
        {
            var unused = arguments.ToList();
            var bound = new object?[parameters.Length];
            for (var index = 0; index < parameters.Length; index++)
            {
                var wanted = parameters[index].ParameterType;
                var match = unused.FindIndex(wanted.IsInstanceOfType);
                if (match >= 0)
                {
                    bound[index] = unused[match];
                    unused.RemoveAt(match);
                }
                else if (Nullable.GetUnderlyingType(wanted) is null)
                {
                    return null;
                }
            }

            return unused.Count == 0 ? bound : null;
        }

        private static object Built(Type type, ILighthouseClock? clock)
        {
            if (clock is not null && type.GetConstructor([typeof(ILighthouseClock)]) is { } withClock)
            {
                return withClock.Invoke([clock]);
            }

            return type.GetConstructor(Type.EmptyTypes)?.Invoke([])
                ?? throw new AssertionException($"{type.Name} cannot be built from the instance's clock alone, or from nothing.");
        }

        private static Type TypeNamed(string name)
            => typeof(Unit).Assembly.GetType($"{ApplicationNamespace}.{name}")
                ?? typeof(Unit).Assembly.GetType($"{DomainNamespace}.{name}")
                ?? throw new AssertionException($"{name} does not exist. Add the class in Flow metrics, so that its answer can be asked for without a metrics service.");

        private static object Source(Func<DateTime, DateTime, IReadOnlyCollection<WorkItem>> closedBetween, IReadOnlyCollection<WorkItem> candidates)
        {
            Func<IReadOnlyCollection<WorkItem>> everyCandidate = () => candidates;
            Func<IReadOnlyCollection<WorkItem>, IReadOnlyList<WorkItem>> withTransitions = items => [.. items];

            return Activator.CreateInstance(TypeNamed("CycleTimeItemSource`1").MakeGenericType(typeof(WorkItem)), closedBetween, everyCandidate, withTransitions)!;
        }

        private static T Read<T>(object entry, string property) => (T)entry.GetType().GetProperty(property)!.GetValue(entry)!;
    }
}
