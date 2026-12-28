using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.API.DTO
{
    // A Delivery rests on enough history when every Feature that still has work does. A finished Feature is left out: its
    // forecast says "day 0", names no Team and never gets the flag, so counting it would report "not enough data" on
    // every Delivery that contains a finished Feature.
    public class DeliverySufficiencyDtoTest
    {
        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        private static readonly FakeLighthouseClock Clock =
            new(new DateTimeOffset(2026, 7, 29, 10, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        private const int TargetDay = 10;
        private const int TailDay = 20;

        private static Dictionary<int, int> SixtyPercentByTargetDay => new() { { TargetDay, 6000 }, { TailDay, 4000 } };

        private static Dictionary<int, int> EightyPercentByTargetDay => new() { { TargetDay, 8000 }, { TailDay, 2000 } };

        private static Dictionary<int, int> NinetyFivePercentByTargetDay => new() { { TargetDay, 9500 }, { TailDay, 500 } };

        [Test]
        public void FromDelivery_ThinHistoryOnAFeatureThatIsNotTheLeastLikely_ReportsInsufficientData()
        {
            // Checkout is the least likely Feature and rests on ample history; Reporting is the most likely and rests on three
            // days of it. The joint number rests on both, so the warning must not depend on Checkout alone.
            var delivery = DeliveryWith(
                FeatureFor("Alpha", 1, remaining: 5, SixtyPercentByTargetDay, hasSufficientData: true),
                FeatureFor("Beta", 2, remaining: 5, NinetyFivePercentByTargetDay, hasSufficientData: false));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.HasSufficientData, Is.False);

                // The rows of the Features keep their own answers; only the Delivery combines them.
                Assert.That(dto.FeatureLikelihoods[0].HasSufficientData, Is.True);
                Assert.That(dto.FeatureLikelihoods[1].HasSufficientData, Is.False);
            }
        }

        [Test]
        public void FromDelivery_EveryFeatureIsFinished_ReportsSufficientDataRatherThanTheSentinelDefault()
        {
            // Every Feature is finished, so there is nothing left to doubt. Reading the flag off a finished Feature's forecast
            // would report "not enough data" on a Delivery that is done.
            var delivery = DeliveryWith(FinishedFeature("Alpha", 1), FinishedFeature("Beta", 2));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.HasSufficientData, Is.True);
                Assert.That(dto.LikelihoodPercentage, Is.EqualTo(100));
            }
        }

        [Test]
        public void FromDelivery_UnforecastableDeliveryWithThinHistoryElsewhere_ReportsBothSignals()
        {
            // A Delivery can be both without a forecast and short of history. "Cannot forecast" wins on screen, but the thin
            // history must still be reported beside it.
            var delivery = DeliveryWith(
                UnforecastableFeature("Meridian", 1),
                FeatureFor("Alpha", 2, remaining: 5, SixtyPercentByTargetDay, hasSufficientData: true),
                FeatureFor("Beta", 3, remaining: 5, NinetyFivePercentByTargetDay, hasSufficientData: false));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dto.LikelihoodPercentage, Is.Null);
                Assert.That(dto.HasSufficientData, Is.False);
            }
        }

        [Test]
        public void FromDelivery_FinishedFeatureAlongsideAWellSupportedOne_StillReportsSufficientData()
        {
            // A finished Feature must not put the "not enough data" sign on the Delivery that contains it.
            var delivery = DeliveryWith(
                FinishedFeature("Legacy", 1),
                FeatureFor("Alpha", 2, remaining: 5, EightyPercentByTargetDay, hasSufficientData: true));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.True);
        }

        [Test]
        public void FromDelivery_FinishedFeatureAlongsideAThinOne_StillReportsInsufficientData()
        {
            // Leaving out finished Features must not leave out the others: a rule that says yes as soon as any Feature is finished
            // passes the test above and fails here.
            var delivery = DeliveryWith(
                FinishedFeature("Legacy", 1),
                FeatureFor("Alpha", 2, remaining: 5, SixtyPercentByTargetDay, hasSufficientData: false));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.False);
        }

        [Test]
        public void FromDelivery_EveryContributingFeatureHasAmpleHistory_KeepsReportingSufficientData()
        {
            var delivery = DeliveryWith(
                FeatureFor("Alpha", 1, remaining: 5, SixtyPercentByTargetDay, hasSufficientData: true),
                FeatureFor("Beta", 2, remaining: 5, NinetyFivePercentByTargetDay, hasSufficientData: true));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.True);
        }

        [Test]
        public void FromDelivery_ThinHistoryOnTheLeastLikelyFeature_KeepsReportingInsufficientData()
        {
            var delivery = DeliveryWith(
                FeatureFor("Alpha", 1, remaining: 5, SixtyPercentByTargetDay, hasSufficientData: false),
                FeatureFor("Beta", 2, remaining: 5, NinetyFivePercentByTargetDay, hasSufficientData: true));

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(delivery), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.False);
        }

        [Test]
        public void FromDelivery_DeliveryWithoutFeatures_ReportsSufficientData()
        {
            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(DeliveryWith()), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.True);
        }

        [Test]
        public void FromDelivery_StaleDoneRowInsideALiveFeature_IsStillCountedByTheFeatureGrainAnd()
        {
            // Beta has finished its share of a Feature that still has work, and its row is the one that rests on too little. The
            // rule looks at the Feature, not at its rows, so that row counts.
            var alpha = new Team { Id = 1, Name = "Alpha" };
            teamsOfTheTest.Add(alpha);
            var beta = new Team { Id = 2, Name = "Beta" };
            teamsOfTheTest.Add(beta);

            var feature = new Feature([(alpha, 5, 8), (beta, 0, 3)]) { Id = 1 };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([
                new WhenForecast(EightyPercentByTargetDay) { TeamId = alpha.Id, NumberOfItems = 5, HasSufficientData = true },
                new WhenForecast(NinetyFivePercentByTargetDay) { TeamId = beta.Id, NumberOfItems = 0, HasSufficientData = false },
            ]);

            var dto = DeliveryWithLikelihoodDto.FromDelivery(ContentsOfADelivery.Of(DeliveryWith(feature)), Clock.Today, NoBlackoutPeriods, OpenToTheReader.Teams(teamsOfTheTest));

            Assert.That(dto.HasSufficientData, Is.False);
        }

        private static Delivery DeliveryWith(params Feature[] features)
        {
            var delivery = new Delivery
            {
                Id = 1,
                Name = "Q3 Launch",
                Date = Clock.TodayAsUtcMidnight.AddDays(TargetDay),
            };

            delivery.Hold(features);

            return delivery;
        }

        private Feature FeatureFor(string teamName, int teamId, int remaining, Dictionary<int, int> histogram, bool hasSufficientData)
        {
            var team = new Team { Id = teamId, Name = teamName };
            teamsOfTheTest.Add(team);
            var feature = new Feature([(team, remaining, remaining + 3)]) { Id = teamId };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([
                new WhenForecast(histogram) { TeamId = team.Id, NumberOfItems = remaining, HasSufficientData = hasSufficientData },
            ]);

            return feature;
        }

        // A finished Feature's forecast as a forecast run writes it: day 0, no Team, and the flag never set. Setting the flag
        // here would hide the case these tests are about.
        private Feature FinishedFeature(string teamName, int teamId)
        {
            var team = new Team { Id = teamId, Name = teamName };
            teamsOfTheTest.Add(team);
            var feature = new Feature([(team, 0, 5)]) { Id = teamId };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast(new Dictionary<int, int> { { 0, 0 } })]);

            return feature;
        }

        private Feature UnforecastableFeature(string teamName, int teamId)
        {
            var team = new Team { Id = teamId, Name = teamName };
            teamsOfTheTest.Add(team);
            var feature = new Feature([(team, 3, 3)]) { Id = teamId };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast([]) { TeamId = team.Id, HasSufficientData = true }]);

            return feature;
        }
    }
}
