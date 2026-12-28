using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Every flow metric, asked for a leaf unit and for an upper unit whose items have the same dates and state changes.
    /// Both get the numbers written here. The items, the dates and the settings are those of
    /// <see cref="LeafAndUpperUnit"/>; what the two levels answer differently is in
    /// <see cref="LevelDifferencesStayAsTheyAreTest"/>.
    /// </summary>
    [TestFixture]
    public class UnitMetricsTest
    {
        private static readonly DateTime FirstDay = new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        private static readonly DateTime LastDay = new(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc);

        // 22 is not there until more items arrive.
        private static readonly int[] ChosenItems = [3, 6, 22];

        private static readonly List<Chart> ProcessBehaviourCharts =
        [
            new("throughput", (metrics, unit, from, to, asOf) => metrics.ThroughputProcessBehaviour(unit, from, to, asOf),
                "Ready by Date, average 0, limits 0 to 1, 2026-03-01 to 2026-03-15: 0 0 1[2]! 0 0 1[4]! 0 0 0 0 1[3]! 1[5]! 0 1[8]! 0"),
            new("arrivals", (metrics, unit, from, to, asOf) => metrics.ArrivalsProcessBehaviour(unit, from, to, asOf),
                "Ready by Date, average 0, limits 0 to 1, 2026-03-01 to 2026-03-15: 0 1[3] 0 1[4] 0! 0! 0! 0! 0! 0! 0! 0! 1[8] 0 0"),
            new("work in progress", (metrics, unit, from, to, asOf) => metrics.WipProcessBehaviour(unit, from, to, asOf),
                "Ready by Date, average 2, limits 2 to 3, 2026-03-01 to 2026-03-15: 3[2,5,6]! 4[2,3,5,6]! 3[3,5,6]! 4[3,4,5,6]! 4[3,4,5,6]! 3[3,5,6]! 3[3,5,6]! 3[3,5,6]! 4[3,5,6,7]! 4[3,5,6,7]! 3[5,6,7]! 2[6,7] 3[6,7,8]! 2[6,7] 2[6,7]"),
            new("total work item age", (metrics, unit, from, to, asOf) => metrics.TotalWorkItemAgeProcessBehaviour(unit, from, to, asOf),
                "Ready by Date, average 13, limits 5 to 21, 2026-03-01 to 2026-03-15: 22[2,5,6]! 26[2,3,5,6]! 14[3,5,6]! 18[3,4,5,6]! 22[3,4,5,6]! 23[3,5,6]! 26[3,5,6]! 29[3,5,6]! 33[3,5,6,7]! 37[3,5,6,7]! 31[5,6,7]! 19[6,7]! 22[6,7,8]! 23[6,7]! 25[6,7]!"),
            new("Cycle Time", (metrics, unit, from, to, asOf) => metrics.CycleTimeProcessBehaviour(unit, from, to, asOf),
                "Ready by DateTime, average 10, limits 8 to 13, 2026-03-03T09:00:00Z to 2026-03-14T09:00:00Z: 16[2]! 3[4]! 10[3] 15[5]! 2[8]!"),
        ];

        private static readonly List<Metric> EveryMetric =
        [
            .. ProcessBehaviourCharts.Select(chart => new Metric($"{chart.Name} process behaviour chart", (metrics, unit, from, to) => Text(chart.Ask(metrics, unit.Unit, from, to, null)), chart.Expected)),
            new("throughput comparison", (metrics, unit, from, to) => Text(metrics.ThroughputComparison(unit.Unit, from, to)),
                "5, 0.3 a day, Total Throughput up +150.0% from 2 (2026-02-14 – 2026-02-28) to 5 (2026-03-01 – 2026-03-15)"),
            new("arrivals per day", (metrics, unit, from, to) => Text(metrics.StartedItems(unit.Unit, from, to)),
                "- / 3 / - / 4 / - / - / - / - / - / - / - / - / 8 / - / -"),
            new("arrivals comparison", (metrics, unit, from, to) => Text(metrics.ArrivalsComparison(unit.Unit, from, to)),
                "3, 0.2 a day, Total Arrivals down -25.0% from 4 (2026-02-14 – 2026-02-28) to 3 (2026-03-01 – 2026-03-15)"),
            new("work in progress per day", (metrics, unit, from, to) => Text(metrics.WorkInProgressOverTime(unit.Unit, from, to)),
                "2,5,6 / 2,3,5,6 / 3,5,6 / 3,4,5,6 / 3,4,5,6 / 3,5,6 / 3,5,6 / 3,5,6 / 3,5,6,7 / 3,5,6,7 / 5,6,7 / 6,7 / 6,7,8 / 6,7 / 6,7"),
            new("work in progress comparison", (metrics, unit, from, to) => Text(metrics.WipComparison(unit.Unit, from, to)),
                "2, WIP down -33.3% from 3 (2026-03-01) to 2 (2026-03-15)"),
            new("total work item age", (metrics, unit, _, to) => Text(metrics.TotalWorkItemAge(unit.Unit, to)),
                "25", OnOneDay: true),
            new("total work item age per day", (metrics, unit, from, to) => string.Join(' ', metrics.DailyTotalWorkItemAge(unit.Unit, from, to)),
                "22 26 14 18 22 23 26 29 33 37 31 19 22 23 25"),
            new("total work item age comparison", (metrics, unit, from, to) => Text(metrics.TotalWorkItemAgeComparison(unit.Unit, from, to)),
                "25, Total Work Item Age up +13.6% from 22 (2026-03-01) to 25 (2026-03-15)"),
            new("work item age percentiles", (metrics, unit, _, to) => Text(metrics.WorkItemAgePercentiles(unit.Unit, to)),
                "50% 7, 70% 7, 85% 7, 95% 7", OnOneDay: true),
            new("Cycle Time percentiles", (metrics, unit, from, to) => Text(metrics.CycleTimePercentiles(unit.Unit, from, to)),
                "50% 3, 70% 10, 85% 15, 95% 15"),
            new("Cycle Time percentiles comparison", (metrics, unit, from, to) => Text(metrics.CycleTimePercentilesComparison(unit.Unit, from, to)),
                "50% 3, 70% 10, 85% 15, 95% 15, Cycle Time Percentiles down  from  (2026-02-14 – 2026-02-28) to  (2026-03-01 – 2026-03-15), 50th 10 to 3, 70th 10 to 10, 85th 10 to 15, 95th 10 to 15"),
            new("Cycle Time outliers", (metrics, unit, from, to) => Text(metrics.CycleTimeOutliers(unit.Unit, from, to, null)),
                "2, 5 above 13.16"),
            new("Build to Review percentiles", (metrics, unit, from, to) => Text(metrics.NamedCycleTimePercentiles(unit.Unit, from, to, LeafAndUpperUnit.BuildToReview)),
                "50% 1, 70% 2, 85% 6, 95% 6"),
            new("Planned to Closed percentiles", (metrics, unit, from, to) => Text(metrics.NamedCycleTimePercentiles(unit.Unit, from, to, LeafAndUpperUnit.PlannedToClosed)),
                "50% 4, 70% 11, 85% 21, 95% 21"),
            new("Build to Review percentiles comparison", (metrics, unit, from, to) => Text(metrics.CycleTimePercentilesComparison(unit.Unit, from, to, LeafAndUpperUnit.BuildToReview)),
                "50% 1, 70% 2, 85% 6, 95% 6, Cycle Time Percentiles down  from  (2026-02-14 – 2026-02-28) to  (2026-03-01 – 2026-03-15), 50th 5 to 1, 70th 7 to 2, 85th 7 to 6, 95th 7 to 6"),
            new("Build to Review outliers", (metrics, unit, from, to) => Text(metrics.CycleTimeOutliers(unit.Unit, from, to, LeafAndUpperUnit.BuildToReview)),
                "5 above 11.653"),
            new("estimates against Cycle Time", (metrics, unit, from, to) => Text(metrics.EstimationVsCycleTime(unit, from, to)),
                "Ready, 4 of 5 estimated in Points: 1 took 3 [4], 3 took 10 [3], 5 took 16 [2], 8 took 15 [5]"),
            new("age in state percentiles", (metrics, unit, from, to) => string.Join(" | ", metrics.AgeInStatePercentiles(unit.Unit, from, to).Select(state => $"{state.State}: {Text(state.Percentiles)}")),
                "Analysis: 50% 2, 70% 2, 85% 3, 95% 3 | Build: 50% 7, 70% 7, 85% 9, 95% 9 | Review: 50% 7, 70% 10, 85% 15, 95% 15"),
            new("cumulative state time", (metrics, unit, from, to) => Text(metrics.CumulativeStateTime(unit.Unit, from, to)),
                "Analysis 12.25 of 5 + 0 of 0, mean 2.042, median 1 | Build 21.75 of 4 + 9.625 of 1, mean 4.35, median 2 | Review 12.604 of 4 + 5.625 of 1, mean 3.151, median 2"),
            new("cumulative state time of chosen items", (metrics, unit, from, to) => Text(metrics.CumulativeStateTime(unit.Unit, from, to, itemIds: ChosenItems)),
                "Analysis 9 of 2 + 0 of 0, mean 3, median 1 | Build 4 of 1 + 9.625 of 1, mean 2, median 2 | Review 2.604 of 1 + 0 of 0, mean 2.604, median 3"),
            new("cumulative state time from Planned to Closed", (metrics, unit, from, to) => Text(metrics.CumulativeStateTime(unit.Unit, from, to, definitionId: LeafAndUpperUnit.PlannedToClosed)),
                "Planned 20 of 5 + 0 of 0, mean 4, median 1 | Analysis 12.25 of 5 + 0 of 0, mean 2.042, median 1 | Build 21.75 of 4 + 9.625 of 1, mean 4.35, median 2 | Review 12.604 of 4 + 5.625 of 1, mean 3.151, median 2"),
            new("cumulative state time of chosen items from Planned to Closed", (metrics, unit, from, to) => Text(metrics.CumulativeStateTime(unit.Unit, from, to, itemIds: ChosenItems, definitionId: LeafAndUpperUnit.PlannedToClosed)),
                "Planned 7 of 2 + 0 of 0, mean 3.5, median 1 | Analysis 9 of 2 + 0 of 0, mean 3, median 1 | Build 4 of 1 + 9.625 of 1, mean 2, median 2 | Review 2.604 of 1 + 0 of 0, mean 2.604, median 3"),
            new("items behind the time in Build", (metrics, unit, from, to) => Text(metrics.CumulativeStateTimeItems(unit.Unit, "Build", from, to)),
                "Build: ITEM-5 11, ITEM-6 9.625, ITEM-2 6, ITEM-3 4, ITEM-4 0.75"),
            new("items behind the time in Review", (metrics, unit, from, to) => Text(metrics.CumulativeStateTimeItems(unit.Unit, "Review", from, to)),
                "Review: ITEM-2 7, ITEM-7 5.625, ITEM-3 2.604, ITEM-5 2, ITEM-4 1"),
            new("chosen items behind the time in Build", (metrics, unit, from, to) => Text(metrics.CumulativeStateTimeItems(unit.Unit, "Build", from, to, ChosenItems)),
                "Build: ITEM-6 9.625, ITEM-3 4"),
            new("items to narrow the state time down to", (metrics, unit, from, to) => string.Join(", ", metrics.CumulativeStateTimeCandidates(unit.Unit, from, to).Items.OrderBy(item => item.WorkItemId).Select(item => $"{item.WorkItemId} {item.ReferenceId} {item.Title} {item.WorkItemType}")),
                "2 ITEM-2 Item 2 Story, 3 ITEM-3 Item 3 Bug, 4 ITEM-4 Item 4 Story, 5 ITEM-5 Item 5 Story, 6 ITEM-6 Item 6 Story, 7 ITEM-7 Item 7 Story"),
            new("flow efficiency", (metrics, unit, from, to) => Text(metrics.FlowEfficiency(unit.Unit, from, to)),
                "70.529 %, 18.229 of 61.854 days waiting"),
            new("predictability score", (metrics, unit, from, to) => Text(metrics.PredictabilityScore(unit.Unit, from, to).PredictabilityScore),
                "0.4"),
            new("predictability score comparison", (metrics, unit, from, to) => Text(metrics.PredictabilityScoreComparison(unit.Unit, from, to)),
                "0.4, Predictability Score up +20pp from 20% (2026-02-14 – 2026-02-28) to 40% (2026-03-01 – 2026-03-15)"),
        ];

        private LeafAndUpperUnit units = null!;

        [SetUp]
        public void GiveEachUnitItsItems() => units = new LeafAndUpperUnit();

        [TearDown]
        public void Forget() => units.Dispose();

        [TestCaseSource(nameof(EveryMetricOnBothLevels))]
        public void Items_with_the_same_dates_and_state_changes_give_the_same_numbers_on_both_levels(Metric metric, UnitLevel level)
        {
            Assert.That(Answer(metric, level), Is.EqualTo(metric.Expected));
        }

        [Test]
        public void Without_a_finished_item_in_the_dates_there_are_no_Cycle_Time_percentiles_and_no_trend([Values] UnitLevel level)
        {
            var nextMonth = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc);
            var unit = units.On(level).Unit;

            var ofTheMonthAfter = units.Metrics.CycleTimePercentiles(unit, nextMonth, nextMonth.AddDays(14));
            var namedOfTheMonthAfter = units.Metrics.NamedCycleTimePercentiles(unit, nextMonth, nextMonth.AddDays(14), LeafAndUpperUnit.BuildToReview);
            var comparedWithNothing = units.Metrics.CycleTimePercentilesComparison(unit, new DateTime(2026, 2, 17, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 2, 24, 0, 0, 0, DateTimeKind.Utc));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ofTheMonthAfter, Is.Empty);
                Assert.That(namedOfTheMonthAfter, Is.Empty);
                Assert.That(Text(comparedWithNothing), Is.EqualTo("50% 11, 70% 11, 85% 11, 95% 11, Cycle Time Percentiles none  from  (2026-02-09 – 2026-02-16) to  (2026-02-17 – 2026-02-24), 50th – to 11, 70th – to 11, 85th – to 11, 95th – to 11"));
            }
        }

        [TestCaseSource(nameof(EveryChartOnBothLevels))]
        public void A_process_behaviour_chart_judges_its_baseline_from_the_day_it_is_asked_about(Chart chart, UnitLevel level)
        {
            units.DoneItemsAreKeptFor(20);
            var unit = units.On(level).Unit;

            var fromToday = chart.Ask(units.Metrics, unit, FirstDay, LastDay, null);
            var fromTheFirstOfMarch = chart.Ask(units.Metrics, unit, FirstDay, LastDay, new DateOnly(2026, 3, 1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(fromToday.Status, Is.EqualTo(BaselineStatus.BaselineInvalid), "On 20 March the baseline starts before the 20 days of done items that are kept.");
                Assert.That(Text(fromTheFirstOfMarch), Is.EqualTo(chart.Expected), "On 1 March it did not, and that chart is not the one remembered for today.");
            }
        }

        [TestCase(UnitLevel.Leaf, "0 0 1 0 0 0 0 0 0 0 1 0 1 0", 0.3)]
        [TestCase(UnitLevel.Upper, "0 0 1 0 0 0 0 0 0 1 1 0 1 0", 0.4)]
        public void The_predictability_score_leaves_out_blackout_days_and_on_a_leaf_unit_what_its_filter_leaves_out(UnitLevel level, string forecastFrom, double expected)
        {
            units.TheLeafUnitFiltersOut("Bug");

            var score = units.Metrics.PredictabilityScore(units.On(level).Unit, FirstDay, LastDay).PredictabilityScore;
            var askedWith = units.LastForecastFrom;
            var comparison = units.Metrics.PredictabilityScoreComparison(units.On(level).Unit, FirstDay, LastDay);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(askedWith, Is.EqualTo(forecastFrom), "The finished items per day the forecast is made from, without 6 March.");
                Assert.That(score, Is.EqualTo(expected));
                Assert.That(comparison.Score, Is.EqualTo(expected));
            }
        }

        [TestCaseSource(nameof(EveryMetricOnBothLevels))]
        public void A_metric_is_remembered_until_the_metrics_of_its_unit_are_dropped(Metric metric, UnitLevel level)
        {
            Answer(metric, level);
            units.MoreItemsArrive();
            var afterMoreItems = Answer(metric, level);
            units.Metrics.DropRemembered(units.On(level).Unit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(afterMoreItems, Is.EqualTo(metric.Expected), "The metric was calculated again although nothing dropped it.");
                Assert.That(Answer(metric, level), Is.Not.EqualTo(afterMoreItems), "The metrics were dropped, and the new items are still missing.");
            }
        }

        [TestCaseSource(nameof(EveryMetricForOtherDatesOnBothLevels))]
        public void A_metric_asked_for_other_dates_is_not_the_one_remembered_for_the_first_dates(Metric metric, UnitLevel level, DateTime from, DateTime to)
        {
            using var neverAskedBefore = new LeafAndUpperUnit();

            var first = Answer(metric, level);
            var forOtherDates = metric.Ask(units.Metrics, units.On(level), from, to);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forOtherDates, Is.Not.EqualTo(first), "Other items belong to the other dates, so this is the answer for 1 to 15 March.");
                Assert.That(forOtherDates, Is.EqualTo(metric.Ask(neverAskedBefore.Metrics, neverAskedBefore.On(level), from, to)), "The answer depends on what was asked before.");
            }
        }

        [TestCase(null, "2, 3, 4, 5, 8")]
        [TestCase(LeafAndUpperUnit.BuildToReview, "3, 4, 5, 7, 8")]
        public void The_Cycle_Time_list_of_an_upper_unit_is_remembered_until_its_metrics_are_dropped(int? definition, string expected)
        {
            CycleTimeListOf(UnitLevel.Upper, definition);
            units.MoreItemsArrive();
            var afterMoreItems = CycleTimeListOf(UnitLevel.Upper, definition);
            units.Metrics.DropRemembered(units.UpperUnit);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(afterMoreItems, Is.EqualTo(expected), "The list was read again although nothing dropped it.");
                Assert.That(CycleTimeListOf(UnitLevel.Upper, definition), Is.EqualTo($"{expected}, 22, 23"), "The metrics were dropped, and the new items are still missing.");
            }
        }

        [TestCase(UnitLevel.Leaf, true, "2 Review, 5 Build, 6 Analysis")]
        [TestCase(UnitLevel.Leaf, false, "2 Review, 5 Build, 6 Analysis")]
        [TestCase(UnitLevel.Upper, true, "2 Closed, 5 Closed, 6 Build")]
        [TestCase(UnitLevel.Upper, false, "2 Closed, 5 Closed, 6 Build")]
        public void The_lists_of_items_and_the_metrics_of_a_unit_keep_their_answers_when_they_are_asked_in_turns(UnitLevel level, bool listsFirst, string inProgressOnTheFirstDay)
        {
            Action[] turns = [() => ListsOf(level), () => EveryMetric.ForEach(metric => Answer(metric, level))];
            foreach (var turn in listsFirst ? turns : turns.Reverse())
            {
                turn();
            }

            units.MoreItemsArrive();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ListsOf(level), Is.EqualTo($"{inProgressOnTheFirstDay} | 6 Build, 7 Review | 2, 3, 4, 5, 8 | 3, 4, 5, 7, 8"), "A list was read again, or a metric took its place.");
                Assert.That(EveryMetric.Where(metric => Answer(metric, level) != metric.Expected).Select(metric => metric.Name), Is.Empty, "These metrics were calculated again, or a list or another metric took their place.");
            }
        }

        [TestCase(UnitLevel.Leaf, UnitLevel.Upper)]
        [TestCase(UnitLevel.Upper, UnitLevel.Leaf)]
        public void Dropping_the_metrics_of_a_unit_keeps_those_of_the_unit_with_the_same_number_on_the_other_level(UnitLevel dropped, UnitLevel kept)
        {
            TotalAgeOn(dropped);
            TotalAgeOn(kept);
            units.MoreItemsArrive();

            units.Metrics.DropRemembered(units.On(dropped).Unit);

            Assert.That((TotalAgeOn(dropped), TotalAgeOn(kept)), Is.EqualTo((112, 25)), "The new items are 87 days old together; only the unit whose metrics were dropped shows them.");
        }

        [Test]
        public void Without_an_item_in_progress_on_the_day_every_work_item_age_percentile_is_zero([Values] UnitLevel level)
        {
            var percentiles = units.Metrics.WorkItemAgePercentiles(units.On(level).Unit, FirstDay.AddYears(-1));

            Assert.That(Text(percentiles), Is.EqualTo("50% 0, 70% 0, 85% 0, 95% 0"));
        }

        [Test]
        public void The_remembered_total_age_per_day_cannot_be_changed_by_whoever_reads_it([Values] UnitLevel level)
        {
            var perDay = (IList<int>)units.Metrics.DailyTotalWorkItemAge(units.On(level).Unit, FirstDay, LastDay);

            Assert.That(() => perDay[0] = 999, Throws.TypeOf<NotSupportedException>());
        }

        [Test]
        public void States_of_a_mapping_are_one_column_of_the_age_in_state_percentiles_at_the_place_of_the_first([Values] UnitLevel level)
        {
            using var world = new UnitWorld();
            Unit unit = level == UnitLevel.Leaf ? world.LeafUnit : world.UpperUnit;
            unit.DoingStates = ["Analysis", "Build", "Validation"];
            unit.StateMappings = [new StateMapping { Name = "Review", States = ["Analysis", "Validation"] }];
            (string, DateTime)[] way = [("Review", UnitWorld.At(3, 2)), ("Build", UnitWorld.At(3, 4)), ("Review", UnitWorld.At(3, 6)), ("Closed", UnitWorld.At(3, 9))];
            world.AddWorkItem(1, UnitWorld.At(3, 1), way);
            world.AddUpperFeatureThatWent(1, UnitWorld.At(3, 1), way);

            var columns = world.Get<IUnitMetrics>().AgeInStatePercentiles(unit, UnitWorld.At(3, 1), UnitWorld.At(3, 15));

            Assert.That(string.Join(", ", columns.Select(column => column.State)), Is.EqualTo("Review, Build"));
        }

        [TestCase(UnitLevel.Leaf, "10", false, false, "none, previous –", TestName = "Nothing_closed_before_gives_no_Predictability_trend_on_a_leaf_unit")]
        [TestCase(UnitLevel.Upper, "10", false, false, "none, previous –", TestName = "Nothing_closed_before_gives_no_Predictability_trend_on_an_upper_unit")]
        [TestCase(UnitLevel.Leaf, "3", false, false, "none, previous ", TestName = "Nothing_closed_now_gives_no_Predictability_comparison_on_a_leaf_unit")]
        [TestCase(UnitLevel.Upper, "3", false, false, "none, previous ", TestName = "Nothing_closed_now_gives_no_Predictability_comparison_on_an_upper_unit")]
        [TestCase(UnitLevel.Leaf, "3,10", true, false, "flat, previous 0%", TestName = "Two_scores_of_zero_with_finished_items_are_flat_on_a_leaf_unit")]
        [TestCase(UnitLevel.Upper, "3,10", true, false, "flat, previous 0%", TestName = "Two_scores_of_zero_with_finished_items_are_flat_on_an_upper_unit")]
        [TestCase(UnitLevel.Leaf, "6,10", false, false, "none, previous –", TestName = "Finished_items_on_blackout_days_only_count_as_none_before_on_a_leaf_unit")]
        [TestCase(UnitLevel.Upper, "6,10", false, false, "none, previous –", TestName = "Finished_items_on_blackout_days_only_count_as_none_before_on_an_upper_unit")]
        [TestCase(UnitLevel.Leaf, "3,10", false, true, "none, previous –", TestName = "Items_the_filter_leaves_out_count_as_none_before_on_a_leaf_unit")]
        public void A_Predictability_trend_needs_finished_items_in_both_periods(UnitLevel level, string closedOnDaysOfMarch, bool scoresZero, bool filtered, string expected)
        {
            using var world = new UnitWorld(forecaster: scoresZero ? new ScoresZero() : null);
            world.Filter.IsOn = filtered;
            foreach (var day in closedOnDaysOfMarch.Split(',').Select(text => int.Parse(text, CultureInfo.InvariantCulture)))
            {
                (string, DateTime)[] way = [("Build", UnitWorld.At(3, 1)), ("Closed", UnitWorld.At(3, day))];
                world.AddWorkItem(day, UnitWorld.At(3, 1), way, type: day < 9 ? "Bug" : "Story");
                world.AddUpperFeatureThatWent(day, UnitWorld.At(3, 1), way);
            }

            Unit unit = level == UnitLevel.Leaf ? world.LeafUnit : world.UpperUnit;
            var comparison = world.Get<IUnitMetrics>().PredictabilityScoreComparison(unit, UnitWorld.At(3, 9), UnitWorld.At(3, 15)).Comparison;

            Assert.That($"{comparison.Direction}, previous {comparison.PreviousValue}", Is.EqualTo(expected));
        }

        private sealed class ScoresZero : IHowManyForecaster
        {
            public HowManyForecast HowMany(Throughput throughput, int days)
                => new(new Dictionary<int, int> { [10] = 60, [0] = 40 }, days, DateTime.UnixEpoch);
        }

        private int TotalAgeOn(UnitLevel level) => units.Metrics.TotalWorkItemAge(units.On(level).Unit, LastDay);

        private string Answer(Metric metric, UnitLevel level) => metric.Ask(units.Metrics, units.On(level), FirstDay, LastDay);

        /// <summary>The items in progress on the first and on the last day, and the items of the default and of the named Cycle Time.</summary>
        private string ListsOf(UnitLevel level)
            => $"{InProgressOn(FirstDay, level)} | {InProgressOn(LastDay, level)} | {CycleTimeListOf(level, null)} | {CycleTimeListOf(level, LeafAndUpperUnit.BuildToReview)}";

        private string InProgressOn(DateTime day, UnitLevel level)
        {
            IEnumerable<WorkItemBase> items = level == UnitLevel.Leaf
                ? units.LeafUnitItems.InProgressOn(units.LeafUnit, day)
                : units.UpperUnitItems.InProgressOn(units.UpperUnit, day);

            return string.Join(", ", items.OrderBy(item => item.Id).Select(item => $"{item.Id} {item.State}"));
        }

        private string CycleTimeListOf(UnitLevel level, int? definition) => Ids(level == UnitLevel.Leaf
            ? units.LeafUnitItems.CycleTimeData(units.LeafUnit, FirstDay, LastDay, definition).Select(entry => entry.WorkItem)
            : units.UpperUnitItems.CycleTimeData(units.UpperUnit, FirstDay, LastDay, definition).Select(entry => entry.Feature));

        private static IEnumerable<TestCaseData> EveryMetricOnBothLevels()
            => EveryMetric.SelectMany(metric => Enum.GetValues<UnitLevel>().Select(level => new TestCaseData(metric, level).SetArgDisplayNames(metric.Name, $"{level}")));

        /// <summary>Only the last day is another one, and then, for a metric that is not about one day, only the first.</summary>
        private static IEnumerable<TestCaseData> EveryMetricForOtherDatesOnBothLevels()
            => from metric in EveryMetric
               from level in Enum.GetValues<UnitLevel>()
               from dates in new[] { (From: FirstDay, To: new DateTime(2026, 3, 8, 0, 0, 0, DateTimeKind.Utc)), (From: new DateTime(2026, 3, 13, 0, 0, 0, DateTimeKind.Utc), To: LastDay) }
               where !metric.OnOneDay || dates.To != LastDay
               select new TestCaseData(metric, level, dates.From, dates.To).SetArgDisplayNames(metric.Name, $"{level}", $"{dates.From:yyyy-MM-dd}", $"{dates.To:yyyy-MM-dd}");

        private static IEnumerable<TestCaseData> EveryChartOnBothLevels()
            => ProcessBehaviourCharts.SelectMany(chart => Enum.GetValues<UnitLevel>().Select(level => new TestCaseData(chart, level).SetArgDisplayNames(chart.Name, $"{level}")));

        // --- The answers in words. Items of one day, or with the same value, stand in no promised order, so they are sorted. ---

        private static string Ids(IEnumerable<WorkItemBase> items) => Ids(items.Select(item => item.Id));

        private static string Ids(IEnumerable<int> ids) => string.Join(", ", ids.Order());

        private static string Text(double number) => number.ToString("0.###", CultureInfo.InvariantCulture);

        private static string Text(RunChartData chart)
            => string.Join(" / ", Enumerable.Range(0, chart.History).Select(day => chart.GetCountOnDay(day) == 0 ? "-" : Ids(chart.WorkItemsPerUnitOfTime[day]).Replace(" ", string.Empty, StringComparison.Ordinal)));

        private static string Text(ProcessBehaviourChart chart)
            => $"{chart.Status} by {chart.XAxisKind}, average {chart.Average}, limits {chart.LowerNaturalProcessLimit} to {chart.UpperNaturalProcessLimit}, {chart.DataPoints.FirstOrDefault()?.XValue} to {chart.DataPoints.LastOrDefault()?.XValue}: "
                + string.Join(' ', chart.DataPoints.Select(point => $"{Text(point.YValue)}{(point.WorkItemIds.Length == 0 ? string.Empty : $"[{string.Join(',', point.WorkItemIds.Order())}]")}{(point.SpecialCauses.Any() ? "!" : string.Empty)}"));

        private static string Text(IEnumerable<PercentileValue> percentiles) => string.Join(", ", percentiles.Select(value => $"{value.Percentile}% {value.Value}"));

        private static string Text(CycleTimePercentilesInfoDto info) => $"{string.Join(", ", info.Percentiles.Select(value => $"{value.Percentile}% {value.Value}"))}, {Text(info.Comparison)}";

        private static string Text(ThroughputInfoDto info) => $"{info.Total}, {Text(info.DailyAverage)} a day, {Text(info.Comparison)}";

        private static string Text(ArrivalsInfoDto info) => $"{info.Total}, {Text(info.DailyAverage)} a day, {Text(info.Comparison)}";

        private static string Text(WipOverviewInfoDto info) => $"{info.Count}, {Text(info.Comparison)}";

        private static string Text(TotalWorkItemAgeInfoDto info) => $"{info.TotalAge}, {Text(info.Comparison)}";

        private static string Text(PredictabilityScoreInfoDto info) => $"{Text(info.Score)}, {Text(info.Comparison)}";

        private static string Text(InfoWidgetComparisonDto comparison)
            => $"{comparison.MetricLabel} {comparison.Direction} {comparison.PercentageDelta} from {comparison.PreviousValue} ({comparison.PreviousLabel}) to {comparison.CurrentValue} ({comparison.CurrentLabel})"
                + string.Concat((comparison.DetailRows ?? []).Select(row => $", {row.Label} {row.PreviousValue} to {row.CurrentValue}"));

        private static string Text(OutlierVerdict verdict)
            => verdict is OutlierVerdict.Limited limited ? $"{Ids(limited.OutlierWorkItemIds)} above {Text(limited.UpperNaturalProcessLimitDays)}" : "no limits";

        private static string Text(EstimationVsCycleTimeResponse response)
            => $"{response.Status}, {response.Diagnostics.MappedCount} of {response.Diagnostics.TotalCount} estimated in {response.EstimationUnit}: "
                + string.Join(", ", response.DataPoints.OrderBy(point => point.EstimationNumericValue).Select(point => $"{point.EstimationDisplayValue} took {point.CycleTime} [{Ids(point.WorkItemIds)}]"));

        private static string Text(CumulativeStateTimeDto stateTime)
            => string.Join(" | ", stateTime.States.Select(row => $"{row.State} {Text(row.CompletedContributionDays)} of {row.CompletedItemCount} + {Text(row.OngoingContributionDays)} of {row.OngoingItemCount}, mean {Text(row.MeanDays)}, median {row.MedianDays}"));

        private static string Text(CumulativeStateTimeItemsDto items)
            => $"{items.State}: {string.Join(", ", items.Items.Select(item => $"{item.ReferenceId} {Text(item.DaysContributed)}"))}";

        private static string Text(FlowEfficiencyInfoDto efficiency) => $"{Text(efficiency.EfficiencyPercent)} %, {Text(efficiency.WaitDays)} of {Text(efficiency.TotalDoingDays)} days waiting";

        public sealed record Metric(string Name, Func<IUnitMetrics, UnitOnItsConnection, DateTime, DateTime, string> Ask, string Expected, bool OnOneDay = false);

        public sealed record Chart(string Name, Func<IUnitMetrics, Unit, DateTime, DateTime, DateOnly?, ProcessBehaviourChart> Ask, string Expected);
    }
}
