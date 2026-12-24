using Lighthouse.Backend.Models;
using static Lighthouse.Backend.Tests.Acceptance.TimeInState.TimedUnit;

namespace Lighthouse.Backend.Tests.Acceptance.TimeInState
{
    /// <summary>
    /// A named Cycle Time whose boundary is a state mapping, or a state inside one, is measured over what a sync
    /// stored: the mapping's name. A unit on either level answers alike.
    /// </summary>
    [TestFixture(UnitLevel.Leaf)]
    [TestFixture(UnitLevel.Upper)]
    public class MeasureOverAMappingByLevelTest(UnitLevel level)
    {
        private const string Backlog = "Backlog";
        private const string Analysis = "Analysis";
        private const string CodeReview = "Code Review";
        private const string Testing = "Testing";
        private const string Waiting = "Waiting";
        private const string Phase = "Phase";
        private const int ReviewToDone = 1;
        private const int TestingToDone = 2;
        private const int AnalysisToDone = 3;
        private const int AnalysisToReview = 4;
        private const int CodeReviewToDone = 5;
        private const int PhaseToDone = 6;

        private static readonly string[] AnalysisReviewWaiting = [Analysis, Review, Waiting];
        private static readonly string[] ReviewWaiting = [Review, Waiting];
        private static readonly string[] EveryState = [Analysis, CodeReview, Testing, Waiting];

        private TimedUnit unit = null!;

        [TearDown]
        public void RemoveTheDatabase() => unit.Dispose();

        [Test]
        public void Each_measure_counts_from_and_to_when_the_item_entered_the_mapping()
        {
            GivenAnItemThatPassedTheMapping(Review);

            var named = unit.CycleTimeData()["A"];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(named[ReviewToDone], Is.EqualTo(7));
                Assert.That(named[TestingToDone], Is.EqualTo(7));
                Assert.That(named[AnalysisToReview], Is.EqualTo(3));
                Assert.That(named[AnalysisToDone], Is.EqualTo(9));
            }
        }

        [TestCase(Phase, "Ghost", PhaseToDone)]
        [TestCase(" Review ", Testing, ReviewToDone)]
        public void A_mapping_is_found_with_a_state_listed_nowhere_or_a_padded_name(string mappingName, string secondState, int definitionId)
        {
            GivenAUnit([new StateMapping { Name = mappingName, States = [CodeReview, secondState] }]);
            GivenTheItemMoved(mappingName.Trim());

            Assert.That(unit.CycleTimeData()["A"][definitionId], Is.EqualTo(7));
        }

        [Test]
        public void The_chart_of_a_measure_shows_the_mapping_once_in_place_of_its_states()
        {
            GivenAnItemThatPassedTheMapping(Review);

            var around = unit.Bars(definitionId: AnalysisToDone).States;
            var fromInside = unit.Bars(definitionId: TestingToDone).States;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(around.Select(bar => bar.State), Is.EqualTo(AnalysisReviewWaiting));
                Assert.That(around[1].TotalDays, Is.GreaterThan(0));
                Assert.That(fromInside.Select(bar => bar.State), Is.EqualTo(ReviewWaiting));
            }
        }

        [Test]
        public void Without_mappings_the_raw_states_are_measured_and_shown()
        {
            GivenAUnit([]);
            unit.ItemStartingIn(Backlog, "A", Day(12), new Move(Analysis, Day(12)), new Move(CodeReview, Day(14)), new Move(Testing, Day(17)), new Move(Done, Day(20)));

            var bars = unit.Bars(definitionId: AnalysisToDone).States;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unit.CycleTimeData()["A"][CodeReviewToDone], Is.EqualTo(7));
                Assert.That(bars.Select(bar => bar.State), Is.EqualTo(EveryState));
                Assert.That(bars[1].TotalDays, Is.GreaterThan(0));
                Assert.That(bars[2].TotalDays, Is.GreaterThan(0));
            }
        }

        private void GivenAnItemThatPassedTheMapping(string mappingName)
        {
            GivenAUnit([new StateMapping { Name = mappingName, States = [CodeReview, Testing] }]);
            GivenTheItemMoved(mappingName);
        }

        private void GivenTheItemMoved(string storedName)
            => unit.ItemStartingIn(Backlog, "A", Day(12), new Move(Analysis, Day(12)), new Move(storedName, Day(14)), new Move(Done, Day(20)));

        private void GivenAUnit(List<StateMapping> mappings) => unit = new TimedUnit(level, settings =>
        {
            settings.ToDoStates = [Backlog];
            settings.DoingStates = [Analysis, CodeReview, Testing, Waiting];
            settings.StateMappings = mappings;
            settings.CycleTimeDefinitions =
            [
                Measure(ReviewToDone, Review),
                Measure(TestingToDone, Testing),
                Measure(AnalysisToDone, Analysis),
                new CycleTimeDefinition { Id = AnalysisToReview, Name = "Analysis to Review", StartState = Analysis, EndState = Review },
                Measure(CodeReviewToDone, CodeReview),
                Measure(PhaseToDone, Phase),
            ];
        });

        private static CycleTimeDefinition Measure(int id, string from)
            => new() { Id = id, Name = $"{from} to Done", StartState = from, EndState = Done };
    }
}
