using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Acceptance.TimeInState.TimedUnit;

namespace Lighthouse.Backend.Tests.Acceptance.TimeInState
{
    /// <summary>
    /// What a unit answers for its named Cycle Times: the items' named values, the chart scoped to the measured
    /// states, and the percentiles widget with its comparison. A unit on either level answers alike.
    /// </summary>
    [TestFixture(UnitLevel.Leaf)]
    [TestFixture(UnitLevel.Upper)]
    public class NamedMeasureByLevelTest(UnitLevel level)
    {
        private const string Backlog = "Backlog";
        private const string Implementation = "Implementation";
        private const int ImplementationToDone = 1;
        private const int BacklogToDone = 2;
        private const int ReviewToDone = 3;
        private const int Phantom = 4;
        private const int Unknown = 999;

        private static readonly string[] EveryClosedItem = ["BOTH", "NEVER-DONE"];
        private static readonly int[] TwentyFourTimes = [20, 20, 20, 20];
        private static readonly int[] ThirtyFourTimes = [30, 30, 30, 30];
        private static readonly string[] OnlyReview = [Review];
        private static readonly string[] ImplementationThenReview = [Implementation, Review];
        private static readonly string[] BacklogUpToDone = [Backlog, Implementation, Review];
        private static readonly string[] DetailRowLabels = ["50th", "70th", "85th", "95th"];
        private static readonly string[] CurrentRows = ["30", "40", "50", "60"];
        private static readonly string[] PreviousRows = ["11", "12", "13", "14"];
        private static readonly string[] CurrentNamedRows = ["25", "35", "45", "55"];
        private static readonly string[] PreviousNamedRows = ["6", "7", "8", "9"];
        private static readonly int[] CurrentPercentiles = [30, 40, 50, 60];
        private static readonly int[] CurrentNamedPercentiles = [25, 35, 45, 55];

        private TimedUnit unit = null!;

        [SetUp]
        public void GiveTheScenarioAUnit() => unit = new TimedUnit(level, WithTheMeasures);

        private static void WithTheMeasures(Unit settings)
        {
            settings.ToDoStates = [Backlog];
            settings.DoingStates = [Implementation, Review];
            settings.CycleTimeDefinitions =
            [
                new CycleTimeDefinition { Id = ImplementationToDone, Name = "Implementation to Done", StartState = Implementation, EndState = Done },
                new CycleTimeDefinition { Id = BacklogToDone, Name = "Lead Time", StartState = Backlog, EndState = Done },
                new CycleTimeDefinition { Id = ReviewToDone, Name = "Review to Done", StartState = Review, EndState = Done },
                new CycleTimeDefinition { Id = Phantom, Name = "Phantom to Done", StartState = "Phantom", EndState = Done },
            ];
        }

        [TearDown]
        public void RemoveTheDatabase() => unit.Dispose();

        [Test]
        public void Each_closed_item_carries_the_value_of_every_measure_it_crossed()
        {
            GivenAClosedItem("BOTH", startedOn: 40);
            unit.ItemStartingIn(Backlog, "NEVER-DONE", Day(40), new Move(Implementation, Day(45)));
            unit.ItemWithStoredDates("NEVER-DONE", Day(40), item =>
            {
                item.StateCategory = StateCategories.Done;
                item.ClosedDate = Day(60);
            });

            unit.ItemStartingIn(Backlog, "RUNNING", Day(40), new Move(Implementation, Day(45)));

            var data = unit.CycleTimeData();
            var byDefault = unit.DefaultCycleTimes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(data.Keys, Is.EquivalentTo(EveryClosedItem));
                Assert.That(byDefault, Is.EquivalentTo(new Dictionary<string, int> { ["BOTH"] = 30, ["NEVER-DONE"] = 21 }));
                Assert.That(data["BOTH"][ImplementationToDone], Is.EqualTo(20));
                Assert.That(data["BOTH"][BacklogToDone], Is.EqualTo(30));
                Assert.That(data["BOTH"].Keys, Does.Not.Contain(Phantom));
                Assert.That(data["NEVER-DONE"].Keys, Does.Not.Contain(ImplementationToDone));
            }
        }

        // The instance is 14 hours ahead, so 09:00 UTC is still that day there and 11:00 UTC is already the next one.
        [TestCase(9, 11, 11)]
        [TestCase(11, 9, 9)]
        public void Days_are_those_of_the_instance_for_a_named_measure_as_for_the_default_one(int startHour, int closeHour, int days)
        {
            unit.Dispose();
            unit = new TimedUnit(level, WithTheMeasures, TestZones.FarAheadOfUtc);
            var started = Day(10).AddHours(startHour);
            unit.ItemStartingIn(Backlog, "NIGHT", started, new Move(Implementation, started), new Move(Done, Day(19).AddHours(closeHour)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.CycleTimeData()["NIGHT"][ImplementationToDone], Is.EqualTo(days));
                Assert.That(unit.DefaultCycleTimes()["NIGHT"], Is.EqualTo(days), "by the default measure");
            }
        }

        [Test]
        public void The_percentiles_are_taken_over_the_named_values_however_few_there_are()
        {
            GivenAClosedItem("BOTH", startedOn: 40);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.CycleTimePercentiles(ImplementationToDone), Is.EqualTo(TwentyFourTimes));
                Assert.That(unit.CycleTimePercentiles(), Is.EqualTo(ThirtyFourTimes));
            }
        }

        [Test]
        public void The_widget_keeps_the_named_and_the_default_answer_and_each_measure_apart()
        {
            GivenAClosedItem("BOTH", startedOn: 40);

            var named = unit.PercentilesInfo(ImplementationToDone);
            var byDefault = unit.PercentilesInfo();
            var zero = unit.PercentilesInfo(0);
            var lead = unit.PercentilesInfo(BacklogToDone);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(named.Percentiles[2].Value, Is.EqualTo(20));
                Assert.That(byDefault.Percentiles[2].Value, Is.EqualTo(30));
                Assert.That(zero.Percentiles[2].Value, Is.EqualTo(30));
                Assert.That(lead.Percentiles[2].Value, Is.EqualTo(30));
            }
        }

        [Test]
        public void The_widget_keeps_answers_for_other_dates_apart()
        {
            GivenAClosedItem("BOTH", startedOn: 40);
            GivenAQuickItem("LATE", startedOn: 100);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.PercentilesInfo(null, Start, Day(90)).Percentiles[2].Value, Is.EqualTo(30));
                Assert.That(unit.PercentilesInfo(null, Day(91), End).Percentiles[2].Value, Is.EqualTo(15));
                Assert.That(unit.PercentilesInfo(ImplementationToDone, Start, Day(90)).Percentiles[2].Value, Is.EqualTo(20));
                Assert.That(unit.PercentilesInfo(ImplementationToDone, Day(91), End).Percentiles[2].Value, Is.EqualTo(5));
            }
        }

        [Test]
        public void The_widget_compares_with_the_equally_long_period_before_row_by_row()
        {
            GivenItemsTaking(startedOn: 40, 10, 20, 30, 40, 50, 60, 70);
            GivenItemsTaking(startedOn: -100, 8, 9, 11, 12, 13, 14, 15);

            var comparison = unit.PercentilesInfo().Comparison;
            var named = unit.PercentilesInfo(ImplementationToDone).Comparison;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(comparison.MetricLabel, Is.EqualTo("Cycle Time Percentiles"));
                Assert.That(comparison.CurrentLabel, Is.EqualTo("2026-06-01 \u2013 2026-11-30"));
                Assert.That(comparison.PreviousLabel, Is.EqualTo("2025-11-30 \u2013 2026-05-31"));
                Assert.That(comparison.DetailRows!.Select(row => row.Label), Is.EqualTo(DetailRowLabels));
                Assert.That(comparison.DetailRows!.Select(row => row.CurrentValue), Is.EqualTo(CurrentRows));
                Assert.That(comparison.DetailRows!.Select(row => row.PreviousValue), Is.EqualTo(PreviousRows));
                Assert.That(named.DetailRows!.Select(row => row.CurrentValue), Is.EqualTo(CurrentNamedRows));
                Assert.That(named.DetailRows!.Select(row => row.PreviousValue), Is.EqualTo(PreviousNamedRows));
                Assert.That(unit.CycleTimePercentiles(), Is.EqualTo(CurrentPercentiles));
                Assert.That(unit.CycleTimePercentiles(ImplementationToDone), Is.EqualTo(CurrentNamedPercentiles));
            }
        }

        [Test]
        public void With_nothing_in_the_period_before_the_previous_value_is_shown_as_absent_and_no_trend_is_claimed()
        {
            GivenAClosedItem("BOTH", startedOn: 40);

            var widget = unit.PercentilesInfo(ImplementationToDone);
            var byDefault = unit.PercentilesInfo();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(widget.Comparison.DetailRows!.Select(row => row.PreviousValue), Is.All.EqualTo("\u2013"));
                Assert.That(byDefault.Comparison.DetailRows!.Select(row => row.PreviousValue), Is.All.EqualTo("\u2013"), "by the default measure");
                Assert.That(widget.Comparison.Direction, Is.EqualTo("none"));
                Assert.That(byDefault.Comparison.Direction, Is.EqualTo("none"), "by the default measure");
            }
        }

        [Test]
        public void With_nothing_closed_in_the_dates_there_are_no_percentiles()
        {
            GivenItemsTaking(startedOn: -100, 8, 9, 11);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.CycleTimePercentiles(), Is.Empty, "by the default measure");
                Assert.That(unit.CycleTimePercentiles(ImplementationToDone), Is.Empty, "by a named measure");
            }
        }

        [Test]
        public void With_nothing_in_the_current_period_the_widget_claims_no_change()
        {
            GivenAQuickItem("BEFORE", startedOn: -100);

            var widget = unit.PercentilesInfo(ImplementationToDone);
            var byDefault = unit.PercentilesInfo();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(widget.Percentiles, Is.Empty);
                Assert.That(widget.Comparison.Direction, Is.EqualTo("none"));
                Assert.That(byDefault.Percentiles, Is.Empty, "by the default measure");
                Assert.That(byDefault.Comparison.Direction, Is.EqualTo("none"), "by the default measure");
            }
        }

        [TestCase(Phantom)]
        [TestCase(Unknown)]
        public void A_measure_that_cannot_be_used_yields_no_percentiles(int definitionId)
        {
            GivenAClosedItem("BOTH", startedOn: 40);

            var widget = unit.PercentilesInfo(definitionId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(widget.Percentiles, Is.Empty);
                Assert.That(widget.Comparison.Direction, Is.EqualTo("none"));
            }
        }

        [Test]
        public void Without_a_usable_measure_the_chart_stays_as_it_is()
        {
            GivenAnItemClosedAndOneRunning();

            var unscoped = unit.Bars().States;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unscoped.Select(bar => bar.State), Is.EqualTo(ImplementationThenReview));
                Assert.That(unit.Bars(definitionId: 0).States, Is.EqualTo(unscoped));
                Assert.That(unit.Bars(definitionId: Phantom).States, Is.EqualTo(unscoped));
            }
        }

        [Test]
        public void The_chart_of_a_measure_shows_the_states_from_its_start_up_to_its_end()
        {
            GivenAnItemClosedAndOneRunning();

            var review = unit.Bars(definitionId: ReviewToDone).States;
            var lead = unit.Bars(definitionId: BacklogToDone).States;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(review.Select(bar => bar.State), Is.EqualTo(OnlyReview));
                Assert.That(review[0].TotalDays, Is.GreaterThan(0));
                Assert.That(lead.Select(bar => bar.State), Is.EqualTo(BacklogUpToDone));
                Assert.That(lead[0].CompletedContributionDays, Is.GreaterThan(0));
                Assert.That(lead[1].OngoingContributionDays, Is.GreaterThan(0));
            }
        }

        // Each takes the given days by the default measure, and five fewer from Implementation to Done.
        private void GivenItemsTaking(int startedOn, params int[] days)
        {
            foreach (var taken in days)
            {
                unit.ItemStartingIn(Backlog, $"{startedOn}-{taken}", Day(startedOn), new Move(Implementation, Day(startedOn + 5)), new Move(Done, Day(startedOn + taken - 1)));
            }
        }

        private void GivenAnItemClosedAndOneRunning()
        {
            unit.ItemStartingIn(Backlog, "CLOSED", Day(10), new Move(Implementation, Day(10)), new Move(Review, Day(15)), new Move(Done, Day(20)));
            unit.ItemStartingIn(Backlog, "RUNNING", Day(13), new Move(Implementation, Day(13)));
        }

        // Thirty days by the default measure, twenty from Implementation to Done.
        private void GivenAClosedItem(string reference, int startedOn)
            => unit.ItemStartingIn(Backlog, reference, Day(startedOn), new Move(Implementation, Day(startedOn + 10)), new Move(Done, Day(startedOn + 29)));

        // Fifteen days by the default measure, five from Implementation to Done.
        private void GivenAQuickItem(string reference, int startedOn)
            => unit.ItemStartingIn(Backlog, reference, Day(startedOn), new Move(Implementation, Day(startedOn + 10)), new Move(Done, Day(startedOn + 14)));
    }
}
