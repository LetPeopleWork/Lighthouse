using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.DTO
{
    // Story #5570 / ADR-112 D8: one un-forecastable feature makes the whole delivery un-forecastable.
    public class DeliveryUnknownForecastDtoTest
    {
        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        // CA1861: inline arrays in NUnit assertions are new-code Sonar violations.
        private static readonly string[] OneMissingTeam = ["Team Pulsar"];
        private static readonly string[] TwoMissingTeams = ["Team Pulsar", "Team Voyager"];

        [Test]
        public void FromDelivery_OneFeatureCannotBeForecast_ReportsNoDeliveryLikelihood()
        {
            var delivery = DeliveryWith(ForecastableFeature(), UnforecastableFeature("Team Pulsar"));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.LikelihoodPercentage, Is.Null);
                Assert.That(dto.CompletionDates, Is.Empty);
                Assert.That(dto.TeamsWithoutForecast, Is.EqualTo(OneMissingTeam));
            }
        }

        [Test]
        public void FromDelivery_EveryFeatureCanBeForecast_StillReportsANumber()
        {
            var delivery = DeliveryWith(ForecastableFeature(), ForecastableFeature());

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.LikelihoodPercentage, Is.Not.Null);
                Assert.That(dto.TeamsWithoutForecast, Is.Empty);
            }
        }

        [Test]
        public void FromDelivery_SeveralTeamsCannotBeForecast_NamesThemAlphabeticallyWithoutRepeating()
        {
            var delivery = DeliveryWith(
                UnforecastableFeature("Team Voyager"),
                UnforecastableFeature("Team Pulsar"),
                UnforecastableFeature("Team Voyager"));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            Assert.That(dto.TeamsWithoutForecast, Is.EqualTo(TwoMissingTeams));
        }

        [Test]
        public void FromDelivery_UnforecastableFeature_ReportsNoLikelihoodAndNoDatesForThatFeature()
        {
            var delivery = DeliveryWith(UnforecastableFeature("Team Pulsar"));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            var featureLikelihood = dto.FeatureLikelihoods.Single();

            using (Assert.EnterMultipleScope())
            {
                // The hazard this story exists to close: the empty-histogram path used to report 100.
                Assert.That(featureLikelihood.LikelihoodPercentage, Is.Null);
                Assert.That(featureLikelihood.CompletionDates, Is.Empty);
                Assert.That(featureLikelihood.TeamsWithoutForecast, Is.EqualTo(OneMissingTeam));
            }
        }

        [Test]
        public void FromDelivery_EveryFeatureUnforecastableAndInsufficient_StillReportsInsufficientData()
        {
            // AC-02.5: the two signals compose - an un-forecastable delivery still answers on data.
            var delivery = DeliveryWith(
                UnforecastableFeature("Team Pulsar", hasSufficientData: false),
                UnforecastableFeature("Team Voyager", hasSufficientData: true));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            // One insufficient contributor is enough - every feature must be sufficient, not merely one.
            Assert.That(dto.HasSufficientData, Is.False);
        }

        [Test]
        public void FromDelivery_EveryFeatureUnforecastableButSufficient_KeepsReportingSufficientData()
        {
            var delivery = DeliveryWith(
                UnforecastableFeature("Team Pulsar"),
                UnforecastableFeature("Team Voyager"));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.True);
        }

        [Test]
        public void FromDelivery_AForecastableFeatureIsInsufficientAndAnotherIsUnknown_ReportsInsufficientData()
        {
            var insufficient = ForecastableFeature();
            ForecastsArrangedForTheFeatures.CompletionRowsOf(insufficient).Single().HasSufficientData = false;

            var delivery = DeliveryWith(insufficient, UnforecastableFeature("Team Pulsar"));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.False);
        }

        [Test]
        public void FromDelivery_ForecastableFeatureIsSufficientButAnUnknownOneIsNot_ReportsInsufficientData()
        {
            // Inverted by Story #5587 slice-02: this pinned the precedence D6 deletes - a forecastable
            // feature answering for the delivery while an un-forecastable one's thin history stayed
            // hidden. The AND now surfaces it, which is AC-02.4's visible delta seen from this side.
            var delivery = DeliveryWith(
                ForecastableFeature(),
                UnforecastableFeature("Team Pulsar", hasSufficientData: false));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(delivery, ForecastsArrangedForTheFeatures.OfEach(delivery.Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.False);
        }

        [Test]
        public void FromDelivery_OneFeatureMissesSeveralTeams_NamesThemAlphabeticallyOnThatFeature()
        {
            var pulsar = new Team { Id = 11, Name = "Team Pulsar" };
            teamsOfTheTest.Add(pulsar);
            var voyager = new Team { Id = 12, Name = "Team Voyager" };
            teamsOfTheTest.Add(voyager);

            var feature = new Feature([(voyager, 3, 3), (pulsar, 2, 2)]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([
                new WhenForecast([]) { TeamId = voyager.Id },
                new WhenForecast([]) { TeamId = pulsar.Id },
            ]);

            var dto = DeliveryWithLikelihoodDto.FromDelivery(DeliveryWith(feature), ForecastsArrangedForTheFeatures.OfEach(DeliveryWith(feature).Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            Assert.That(dto.FeatureLikelihoods.Single().TeamsWithoutForecast, Is.EqualTo(TwoMissingTeams));
        }

        [Test]
        public void FromDelivery_ContributingPairHasNoForecastRow_ReportsUnknownAndNamesThatTeam()
        {
            // Story #5587, DDD-7/DDD-8. A team added to an already-forecast feature by work-item sync
            // has remaining work and NO Forecasts row - so today TeamsWithoutForecast cannot see it, the
            // delivery reports a number, and that number quietly assumes the new team's work is done.
            // The delivery must say "cannot forecast" and NAME the team; GetTeamsWithoutForecast ->
            // feature.TeamsWithoutForecast is the only path that names teams, which is why the
            // detection has to live at feature grain.
            var forecasting = new Team { Id = 21, Name = "Team Gravity" };
            teamsOfTheTest.Add(forecasting);
            var newlySynced = new Team { Id = 22, Name = "Team Pulsar" };
            teamsOfTheTest.Add(newlySynced);

            var feature = new Feature([(forecasting, 3, 3), (newlySynced, 2, 2)]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([
                new WhenForecast(new Dictionary<int, int> { { 10, 100 } }) { TeamId = forecasting.Id, HasSufficientData = true },
            ]);

            var dto = DeliveryWithLikelihoodDto.FromDelivery(DeliveryWith(feature), ForecastsArrangedForTheFeatures.OfEach(DeliveryWith(feature).Features), TestToday.Ambient, NoBlackoutPeriods, NamesOfTheTeams.Of(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.LikelihoodPercentage, Is.Null);
                Assert.That(dto.CompletionDates, Is.Empty);
                Assert.That(dto.TeamsWithoutForecast, Is.EqualTo(OneMissingTeam));
            }
        }

        private static Delivery DeliveryWith(params Feature[] features)
        {
            var delivery = new Delivery
            {
                Id = 1,
                Name = "Release 1",
                Date = TestToday.FrozenNow.UtcDateTime.AddDays(30),
            };

            delivery.ReplaceFeatures(features);

            return delivery;
        }

        private Feature ForecastableFeature()
        {
            var team = new Team { Id = 1, Name = "Team Gravity" };
            teamsOfTheTest.Add(team);
            var feature = new Feature([(team, 5, 5)]) { Id = 1 };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast(new Dictionary<int, int> { { 10, 100 } }) { TeamId = team.Id, HasSufficientData = true }]);

            return feature;
        }

        private Feature UnforecastableFeature(string teamName, bool hasSufficientData = true)
        {
            var team = new Team { Id = teamName.GetHashCode(StringComparison.Ordinal), Name = teamName };
            teamsOfTheTest.Add(team);
            var feature = new Feature([(team, 3, 3)]) { Id = 2 };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast([]) { TeamId = team.Id, HasSufficientData = hasSufficientData }]);

            return feature;
        }
    }
}
