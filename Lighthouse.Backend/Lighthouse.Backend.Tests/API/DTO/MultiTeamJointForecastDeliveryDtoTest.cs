using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.API.DTO
{
    // The delivery likelihood of a multi-team feature is at most the likelihood of any single contributing
    // team. Both teams carry the same two-value histogram, so a target date on the median gives 50 % per
    // team and 25 % jointly.
    [TestFixture]
    public class MultiTeamJointForecastDeliveryDtoTest
    {
        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        private const int MedianDays = 5;
        private const int TailDays = 40;

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        private static DateTime TodayAtMidnight => TestToday.Ambient.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        [Test]
        public void MultiTeamFeature_LikelihoodIsTheJointProbabilityNotTheWorstTeams()
        {
            var teamA = new Team { Id = 1, Name = "Team A" };
            teamsOfTheTest.Add(teamA);
            var teamB = new Team { Id = 2, Name = "Team B" };
            teamsOfTheTest.Add(teamB);
            var feature = new Feature([(teamA, 3, 3), (teamB, 3, 3)]) { Id = 1, Name = "Feature", Order = "12" };

            var forecastTeamA = SingleTeamForecast();
            forecastTeamA.TeamId = teamA.Id;
            var forecastTeamB = SingleTeamForecast();
            forecastTeamB.TeamId = teamB.Id;
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([forecastTeamA, forecastTeamB]);

            var delivery = new Delivery { Id = 1, Name = "Release 1", Date = TodayAtMidnight.AddDays(MedianDays) };
            delivery.ReplaceFeatures([feature]);

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, UnitNames.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(SingleTeamForecast().GetLikelihood(MedianDays), Is.EqualTo(50).Within(0.01), "single contributing team");
                Assert.That(dto.FeatureLikelihoods.Single().LikelihoodPercentage, Is.EqualTo(25).Within(0.01), "joint likelihood");
            }
        }

        private static WhenForecast SingleTeamForecast()
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[MedianDays] = 5000;
            simulation.SimulationResults[TailDays] = 5000;

            return new WhenForecast(simulation, TestToday.FrozenNow.UtcDateTime) { HasSufficientData = true };
        }
    }
}
