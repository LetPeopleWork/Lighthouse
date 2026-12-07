using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Tests.API.DTO
{
    [TestFixture]
    public class BlackoutForecastShiftDeliveryDtoTest
    {
        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        private const int WorkingDaysToCompletion = 10;

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        private static DateTime TodayAtMidnight => TestToday.Ambient.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        [Test]
        public void FeatureWithFutureBlackoutDays_FeaturePercentileDateStepsOverTheBlackoutSpan()
        {
            var dto = DeliveryRowOf(FeatureOfOneTeam(), BlackoutFromDay(3, 4));

            Assert.That(FeatureDateAt85(dto), Is.EqualTo(TodayAtMidnight.AddDays(12)));
        }

        [Test]
        public void FeatureWithNoBlackoutPeriods_FeaturePercentileDateUnchanged()
        {
            var dto = DeliveryRowOf(FeatureOfOneTeam(), NoBlackoutPeriods);

            Assert.That(FeatureDateAt85(dto), Is.EqualTo(TodayAtMidnight.AddDays(WorkingDaysToCompletion)));
        }

        [Test]
        public void MultiTeamFeatureWithBlackoutDays_StillForecastsPerTeamThenStepsTheWorstCaseDate()
        {
            var dto = DeliveryRowOf(FeatureOfTwoTeams(), BlackoutFromDay(3, 4));

            Assert.That(FeatureDateAt85(dto), Is.EqualTo(TodayAtMidnight.AddDays(12)));
        }

        private static DateTime FeatureDateAt85(DeliveryWithLikelihoodDto dto)
            => dto.FeatureLikelihoods.Single().CompletionDates.Single(d => d.Probability == 85).ExpectedDate;

        private BlackoutPeriod[] BlackoutFromDay(int first, int last) =>
        [
            new BlackoutPeriod
            {
                Start = TestToday.Ambient.AddDays(first),
                End = TestToday.Ambient.AddDays(last),
                Description = "Company shutdown",
            },
        ];

        private DeliveryWithLikelihoodDto DeliveryRowOf(Feature feature, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            var delivery = new Delivery { Id = 1, Name = "Release 1", Date = TodayAtMidnight.AddDays(30) };
            delivery.ReplaceFeatures([feature]);

            return DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, blackoutPeriods, UnitNames.Of(teamsOfTheTest));
        }

        private Feature FeatureOfOneTeam()
        {
            var team = new Team { Id = 1, Name = "Test Team" };
            teamsOfTheTest.Add(team);
            var feature = new Feature(team, 5) { Id = 1, Name = "Feature", Order = "12" };

            var forecast = DeterministicForecast(WorkingDaysToCompletion);
            forecast.TeamId = team.Id;
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([forecast]);

            return feature;
        }

        private Feature FeatureOfTwoTeams()
        {
            var teamA = new Team { Id = 1, Name = "Team A" };
            teamsOfTheTest.Add(teamA);
            var teamB = new Team { Id = 2, Name = "Team B" };
            teamsOfTheTest.Add(teamB);
            var feature = new Feature([(teamA, 3, 3), (teamB, 2, 2)]) { Id = 1, Name = "Feature", Order = "12" };

            var forecastTeamA = DeterministicForecast(WorkingDaysToCompletion);
            forecastTeamA.TeamId = teamA.Id;
            var forecastTeamB = DeterministicForecast(WorkingDaysToCompletion - 3);
            forecastTeamB.TeamId = teamB.Id;
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([forecastTeamA, forecastTeamB]);

            return feature;
        }

        private static WhenForecast DeterministicForecast(int workingDays)
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[workingDays] = 100;
            return new WhenForecast(simulation, TestToday.FrozenNow.UtcDateTime) { HasSufficientData = true };
        }
    }
}
