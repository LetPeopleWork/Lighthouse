using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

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

        private static readonly DateOnly March10 = new(2026, 3, 10);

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

        [Test]
        public void TwoBlackoutDaysBeforeTheTargetDate_AreNotCountedInTheLikelihood()
        {
            // Half the runs are done in 9 working days and half in 11; of the 11 days to the target, 2 are blacked out.
            var forecast = new WhenForecast(new Dictionary<int, int> { [9] = 50, [11] = 50 }) { TotalTrials = 100, HasSufficientData = true };

            var dto = DeliveryRowOf(DeliveryOn(March10.AddDays(11), FeatureOfOneTeam(forecast)), March10, BlackoutCalendarOf([OneOff(March10.AddDays(3), March10.AddDays(4))], []));

            Assert.That(dto.FeatureLikelihoods.Single().LikelihoodPercentage, Is.EqualTo(50));
        }

        [Test]
        public void WeekendRuleWithoutEnd_CountsPastTheTargetDateAsFarAsTheForecastRuns()
        {
            var delivery = DeliveryOn(March10.AddDays(1), FeatureOfOneTeam(DeterministicForecast(30)));

            var dto = DeliveryRowOf(delivery, March10, BlackoutCalendarOf([], [WeekendsOff()]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeatureDateAt85(dto), Is.EqualTo(Midnight(2026, 4, 21)), "the Feature's own date");
                Assert.That(DeliveryDateAt(dto, 85), Is.EqualTo(Midnight(2026, 4, 21)), "the Delivery's date");
            }
        }

        [Test]
        public void WeekendRuleWithoutEnd_TwoTeamsWithLongTails_CountsAsFarAsTheDeliveryRuns()
        {
            // Each Team is done by day 20 in 95 of 100 runs and by day 100 in the rest. Both must finish,
            // so the Delivery's 95th is day 100 while each Feature's own is day 20.
            var delivery = DeliveryOn(March10.AddDays(1), FeatureWithLongTail(1), FeatureWithLongTail(2));

            var dto = DeliveryRowOf(delivery, March10, BlackoutCalendarOf([], [WeekendsOff()]));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    dto.FeatureLikelihoods.Select(feature => feature.CompletionDates.Single(d => d.Probability == 95).ExpectedDate),
                    Is.All.EqualTo(Midnight(2026, 4, 7)), "each Feature's own 95th");
                Assert.That(DeliveryDateAt(dto, 85), Is.EqualTo(Midnight(2026, 4, 7)), "the Delivery's 85th");
                Assert.That(DeliveryDateAt(dto, 95), Is.EqualTo(Midnight(2026, 7, 28)), "the Delivery's 95th");
            }
        }

        private static DateTime Midnight(int year, int month, int day) => new(year, month, day, 0, 0, 0, DateTimeKind.Utc);

        private static DateTime DeliveryDateAt(DeliveryWithLikelihoodDto dto, int probability)
            => dto.CompletionDates.Single(d => d.Probability == probability).ExpectedDate;

        private static BlackoutPeriod OneOff(DateOnly first, DateOnly last) => new(first, last, "Company shutdown");

        private static RecurringBlackoutRule WeekendsOff()
            => new([DayOfWeek.Saturday, DayOfWeek.Sunday], 1, new DateOnly(2026, 1, 5), null, "Weekends");

        private static BlackoutPeriodService BlackoutCalendarOf(BlackoutPeriod[] periods, RecurringBlackoutRule[] rules)
            => new(
                Mock.Of<IBlackoutPeriodStore>(store => store.GetAll() == periods.AsQueryable()),
                Mock.Of<IRecurringBlackoutRuleStore>(store => store.GetAll() == rules.AsQueryable()),
                Mock.Of<IDomainEventDispatcher>(),
                new SetUpLicence(Mock.Of<ILicenseService>()));

        private static Delivery DeliveryOn(DateOnly target, params Feature[] features)
        {
            var delivery = new Delivery { Id = 1, Name = "Release 1", Date = target.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) };
            delivery.Hold([.. features]);
            return delivery;
        }

        // The days are read as the Delivery list reads them: over the window the projector asks the calendar for.
        private DeliveryWithLikelihoodDto DeliveryRowOf(Delivery delivery, DateOnly today, BlackoutPeriodService calendar)
        {
            var contents = ContentsOfADelivery.Of(delivery);
            var blackoutPeriods = new DeliveryMetricValuesProjector(calendar).BlackoutPeriodsFor([contents], today);

            return DeliveryWithLikelihoodDto.FromDelivery(contents, today, blackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));
        }

        private Feature FeatureOfOneTeam(WhenForecast forecast)
            => FeatureOfTeam(1, forecast);

        private Feature FeatureWithLongTail(int teamId)
            => FeatureOfTeam(teamId, new WhenForecast(new Dictionary<int, int> { [20] = 95, [100] = 5 }) { TotalTrials = 100, HasSufficientData = true });

        private Feature FeatureOfTeam(int teamId, WhenForecast forecast)
        {
            var team = new Team { Id = teamId, Name = $"Team {teamId}" };
            teamsOfTheTest.Add(team);
            var feature = new Feature(team, 5) { Id = teamId, Name = $"Feature {teamId}", Order = $"{teamId}" };

            forecast.TeamId = team.Id;
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([forecast]);

            return feature;
        }

        private static DateTime FeatureDateAt85(DeliveryWithLikelihoodDto dto)
            => dto.FeatureLikelihoods.Single().CompletionDates.Single(d => d.Probability == 85).ExpectedDate;

        private BlackoutPeriod[] BlackoutFromDay(int first, int last) =>
        [
            new BlackoutPeriod(TestToday.Ambient.AddDays(first), TestToday.Ambient.AddDays(last), "Company shutdown"),
        ];

        private DeliveryWithLikelihoodDto DeliveryRowOf(Feature feature, IReadOnlyList<BlackoutPeriod> blackoutPeriods)
        {
            var delivery = new Delivery { Id = 1, Name = "Release 1", Date = TodayAtMidnight.AddDays(30) };
            delivery.Hold([feature]);

            return DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), TestToday.Ambient, blackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));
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
