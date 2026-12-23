using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    /// <summary>What a forecast works out once about its rows: whether anything waits, and which rows hold which up.</summary>
    [TestFixture]
    public class ForecastRunPlanTest
    {
        private static readonly int[] TheFirstRow = [0];

        private static readonly Team TheTeam = new() { Id = 1, Name = "Payments", FeatureWIP = 1 };

        private static Feature AFeature(int id, string referenceId)
            => new(TheTeam, 3) { Id = id, Name = referenceId, ReferenceId = referenceId };

        private static ForecastRunPlan PlanOf(List<SimulationResult> rows, ForecastWaits waits)
            => ForecastRunPlan.For(
                rows,
                new Dictionary<int, ForecastSample> { [TheTeam.Id] = new([1, 2, 1]) },
                FeatureWipOfTheTeams.In(rows),
                waits);

        private static ForecastWaits FeatureTwoWaitsOnFeatureOne()
            => ForecastWaits.From(new HonouredDependencies([new DependencyVerdict("F-2", "F-1", null, false)]));

        /// <summary>The number is written out because it has to stay the same over a restart, an upgrade and another machine.</summary>
        [TestCase(1)]
        [TestCase(57)]
        public void A_Team_draws_from_a_place_its_name_decides_whatever_its_id_is(int id)
        {
            var team = new Team { Id = id, Name = "Payments", FeatureWIP = 1 };
            var rows = new List<SimulationResult> { new(team, null!, 3) };

            var plan = ForecastRunPlan.For(rows, new Dictionary<int, ForecastSample> { [id] = new([1, 2, 1]) }, FeatureWipOfTheTeams.In(rows), ForecastWaits.Nothing);

            Assert.That(plan.WhereTeamDraws(0), Is.EqualTo(1_478_241_891));
        }

        [Test]
        public void A_forecast_in_which_nothing_waits_says_so_and_nothing_holds_a_row_up()
        {
            var rows = new List<SimulationResult> { new(TheTeam, AFeature(1, "F-1"), 3), new(TheTeam, AFeature(2, "F-2"), 3) };

            var plan = PlanOf(rows, ForecastWaits.Nothing);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(plan.NobodyWaitsForAnything, Is.True);
                Assert.That(plan.MustFinishFirst(0), Is.Empty);
                Assert.That(plan.MustFinishFirst(1), Is.Empty);
            }
        }

        [Test]
        public void A_row_waits_for_every_row_of_the_Feature_it_waits_on_and_a_row_without_a_Feature_for_none()
        {
            var rows = new List<SimulationResult>
            {
                new(TheTeam, AFeature(1, "F-1"), 3),
                new(TheTeam, null!, 2),
                new(TheTeam, AFeature(2, "F-2"), 3),
            };

            var plan = PlanOf(rows, FeatureTwoWaitsOnFeatureOne());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(plan.NobodyWaitsForAnything, Is.False);
                Assert.That(plan.MustFinishFirst(0), Is.Empty);
                Assert.That(plan.MustFinishFirst(1), Is.Empty);
                Assert.That(plan.MustFinishFirst(2), Is.EqualTo(TheFirstRow));
                Assert.That(plan.FeatureOf(1), Is.EqualTo(ForecastRunPlan.NoFeature));
            }
        }

        [Test]
        public void A_Team_in_the_forecast_without_a_Feature_WIP_read_for_it_is_refused_and_named()
        {
            var rows = new List<SimulationResult> { new(TheTeam, AFeature(1, "F-1"), 3) };

            var failure = Assert.Throws<InvalidOperationException>(() => ForecastRunPlan.For(
                rows,
                new Dictionary<int, ForecastSample> { [TheTeam.Id] = new([1]) },
                new Dictionary<int, FeatureWip>(),
                ForecastWaits.Nothing));

            Assert.That(failure?.Message, Does.Contain("Team 1 takes part in the forecast, but no Feature WIP was read for it"));
        }
    }
}
