using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Models
{
    // The numbers of a Delivery: the guards are decided first, and the combination across Teams is left to
    // OutlookDates, so both the headline likelihood and the 70/85/95 dates come off one joint histogram.
    //
    // Guard order: (1) no features -> 0 %; (2) any feature that cannot be forecast -> unknown, teams named, BEFORE
    // the maths; (3) no remaining work -> 100 % with the day-0 marker; (4) a contributing pair with no forecast row
    // -> unknown (backstop); (5) the joint. Guards 1 and 2 cannot both hold, so no test here checks their order:
    // it could never fail.
    public class DeliveryJointForecastTest
    {
        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        private static readonly BlackoutPeriod[] NoBlackoutPeriods = [];

        private static readonly FakeLighthouseClock Clock =
            new(new DateTimeOffset(2026, 7, 29, 10, 0, 0, TimeSpan.Zero), TimeZoneInfo.Utc);

        private const int TargetDay = 10;
        private const int TailDay = 20;

        // Hoisted rather than inline: CA1861 fires on constant arrays inside assertions, and the Sonar
        // gate allows zero new issues of any severity.
        private static readonly string[] ExpectedTeamsInOrder = ["Alpha", "Zeta"];

        private static readonly double?[] ExpectedMarginalRowLikelihoods = [72, 95];

        // Cumulative probability at TargetDay: .90 / .80 / .95 - the three-way fixture from DISCUSS.
        private static Dictionary<int, int> NinetyPercentByTargetDay => new() { { TargetDay, 9000 }, { TailDay, 1000 } };

        private static Dictionary<int, int> EightyPercentByTargetDay => new() { { TargetDay, 8000 }, { TailDay, 2000 } };

        private static Dictionary<int, int> NinetyFivePercentByTargetDay => new() { { TargetDay, 9500 }, { TailDay, 500 } };

        [Test]
        public void CalculateMetrics_DeliveryWithoutFeatures_ReportsZeroPercentAndNoDates()
        {
            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay));

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.Zero);
                Assert.That(metrics.WhenDistribution, Is.Empty);
                Assert.That(metrics.FeatureBreakdown, Is.Empty);
            }
        }

        [Test]
        public void CalculateMetrics_EveryFeatureCannotBeForecast_ReportsUnknownRatherThanZeroPercent()
        {
            // A comparison with a missing likelihood is false in C#, so a rule that looks for the least likely Feature finds none
            // here and would report 0 % where nothing is known.
            var delivery = DeliveryOn(
                Clock.TodayAsUtcMidnight.AddDays(TargetDay),
                UnforecastableFeature(1, "Meridian"),
                UnforecastableFeature(2, "Pulsar"));

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.Null);
                Assert.That(metrics.WhenDistribution, Is.Empty);
            }
        }

        [Test]
        public void CalculateMetrics_OneFeatureCannotBeForecast_ReportsUnknownAndNoDates()
        {
            // One Feature without a forecast makes the whole Delivery unknown: no number is given for the rest of it.
            var delivery = DeliveryOn(
                Clock.TodayAsUtcMidnight.AddDays(TargetDay),
                FeatureFor([new Row(TeamNamed(1, "Alpha"), 3, NinetyPercentByTargetDay)]),
                UnforecastableFeature(2, "Meridian"));

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.Null);
                Assert.That(metrics.WhenDistribution, Is.Empty);
            }
        }

        [Test]
        public void CalculateMetrics_EveryFeatureWasAlreadyFinishedAtTheLastForecastRun_ReportsHundredPercentForToday()
        {
            // A finished Feature's forecast has no trials, and a likelihood read from no trials is 0 %. So a finished Delivery
            // gets its 100 % from a rule of its own.
            var team = TeamNamed(1, "Alpha");
            var finished = new Feature([(team, 0, 5)]) { Id = Interlocked.Increment(ref lastFeatureId) };
            ForecastsArrangedForTheFeatures.Of(finished).ReplaceCompletion([new WhenForecast(new Dictionary<int, int> { { 0, 0 } })]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), finished);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.EqualTo(100));
                Assert.That(
                    metrics.WhenDistribution.Select(percentile => percentile.ExpectedDate),
                    Has.All.EqualTo(Clock.TodayAsUtcMidnight));
            }
        }

        [Test]
        public void CalculateMetrics_DeliveryFinishedBetweenForecastRuns_MovesEveryPercentileDateToToday()
        {
            // The work was finished after the last forecast run, so the stored rows still hold dates in the future. The Delivery is
            // done, so its dates are today.
            var team = TeamNamed(1, "Alpha");
            var finished = new Feature([(team, 0, 5)]) { Id = Interlocked.Increment(ref lastFeatureId) };
            ForecastsArrangedForTheFeatures.Of(finished).ReplaceCompletion([
                new WhenForecast(new Dictionary<int, int> { { 50, 10000 } }) { TeamId = team.Id, HasSufficientData = true },
            ]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), finished);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.EqualTo(100));
                Assert.That(
                    metrics.WhenDistribution.Select(percentile => percentile.ExpectedDate),
                    Has.All.EqualTo(Clock.TodayAsUtcMidnight));
            }
        }

        [Test]
        public void CalculateMetrics_TwoFeaturesOnSeparateTeams_HeadlineAndPercentileDatesComeFromTheJointHistogram()
        {
            // Two independent Teams are each 90 % likely by the delivery date, so both together are .90 x .90 = .81. The 85th
            // percentile then falls past the delivery date: the likelihood drops and the dates move out.
            var checkout = FeatureFor([new Row(TeamNamed(1, "Alpha"), 3, NinetyPercentByTargetDay)]);
            var reporting = FeatureFor([new Row(TeamNamed(2, "Beta"), 3, NinetyPercentByTargetDay)]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), checkout, reporting);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.EqualTo(81).Within(0.001));
                Assert.That(DateAt(metrics, 70), Is.EqualTo(Clock.TodayAsUtcMidnight.AddDays(TargetDay)));
                Assert.That(DateAt(metrics, 85), Is.EqualTo(Clock.TodayAsUtcMidnight.AddDays(TailDay)));
                Assert.That(DateAt(metrics, 95), Is.EqualTo(Clock.TodayAsUtcMidnight.AddDays(TailDay)));
            }
        }

        [Test]
        public void CalculateMetrics_ThreeWayFixture_HeadlineIsSeventyTwoAndEqualsTheGoverningBreakdownRow()
        {
            // The two wrong ways to combine give other numbers here: multiplying the Features gives 68.4, and taking each Team's
            // part from the Feature's combined forecast gives 51.84. That the right one, 72, equals Checkout's own number is
            // because Checkout decides the date alone.
            var alpha = TeamNamed(1, "Alpha");
            var beta = TeamNamed(2, "Beta");

            var checkout = FeatureFor([new Row(alpha, 3, NinetyPercentByTargetDay), new Row(beta, 3, EightyPercentByTargetDay)]);
            var reporting = FeatureFor([new Row(beta, 4, NinetyFivePercentByTargetDay)]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), checkout, reporting);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.EqualTo(72).Within(0.001));
                // The exact pair, not just ">= 72": rows that had gone joint too would all read 72 and
                // an at-least assertion would still pass. The rows are marginals and stay marginals.
                Assert.That(metrics.FeatureBreakdown.Select(row => row.Likelihood), Is.EqualTo(ExpectedMarginalRowLikelihoods).Within(0.001));
            }
        }

        [Test]
        public void CalculateMetrics_ContributingPairHasNoForecastRow_ReportsUnknownRatherThanASilentCertainty()
        {
            // A Team added to a Feature after its last forecast has work left and no forecast row. Leaving that Team out would
            // assume that its work is already done.
            var alpha = TeamNamed(1, "Alpha");
            var newlySynced = TeamNamed(2, "Beta");

            var checkout = FeatureFor([new Row(alpha, 3, NinetyPercentByTargetDay), new Row(newlySynced, 3, null)]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), checkout);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.Null);
                Assert.That(metrics.WhenDistribution, Is.Empty);
            }
        }

        [Test]
        public void CalculateMetrics_ContributingPairHasNoForecastRowAndNoTeamNavigation_StillReportsUnknown()
        {
            // Without its Team loaded, a pair of Team and Feature cannot be named, so the check that names the Teams leaves it out. The
            // check on the rows that the numbers are made from still has to catch it.
            var alpha = TeamNamed(1, "Alpha");

            var checkout = FeatureFor([new Row(alpha, 3, NinetyPercentByTargetDay)]);
            checkout.FeatureWork.Add(new FeatureWork { TeamId = 99, RemainingWorkItems = 3, TotalWorkItems = 3 });

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), checkout);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.Null);
                Assert.That(metrics.WhenDistribution, Is.Empty);
            }
        }

        [Test]
        public void CalculateMetrics_DeliveryWithoutADate_KeepsReportingHundredPercentAndPublishesTheJointDates()
        {
            // A Delivery without a date can only come from the constructor the database uses. It reads 100 %, as a Feature does for
            // a missing date, where counting working days to it would give 0 %.
            var checkout = FeatureFor([new Row(TeamNamed(1, "Alpha"), 3, NinetyPercentByTargetDay)]);
            var reporting = FeatureFor([new Row(TeamNamed(2, "Beta"), 3, NinetyPercentByTargetDay)]);

            var delivery = DeliveryOn(default, checkout, reporting);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(delivery.Date, Is.Default);
                Assert.That(metrics.LikelihoodPercentage, Is.EqualTo(100));
                Assert.That(DateAt(metrics, 85), Is.EqualTo(Clock.TodayAsUtcMidnight.AddDays(TailDay)));
            }
        }

        [Test]
        public void CalculateMetrics_LateAndEarlyFeatureOnSeparateTeams_PercentileDatesAreNeverEarlierThanTheLatestFeature()
        {
            // The Delivery is never more likely than any of its Features, so its dates cannot be earlier than theirs.
            var late = FeatureFor([new Row(TeamNamed(1, "Alpha"), 5, new Dictionary<int, int> { { 50, 100 } })]);
            var early = FeatureFor([new Row(TeamNamed(2, "Beta"), 5, new Dictionary<int, int> { { 5, 100 } })]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(200), late, early);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 70, 85, 95);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    metrics.WhenDistribution.Select(percentile => percentile.ExpectedDate),
                    Has.All.EqualTo(Clock.TodayAsUtcMidnight.AddDays(50)));
            }
        }

        [Test]
        public void CalculateMetrics_OverdueDelivery_ReportsZeroPercentAndStillSaysWhenItWillLand()
        {
            // 0 % is an answer and the most important one to see. An empty distribution would be recorded as "no forecast", so the
            // Deliveries in most trouble would stop reporting.
            var checkout = FeatureFor([new Row(TeamNamed(1, "Alpha"), 5, new Dictionary<int, int> { { 50, 100 } })]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(-5), checkout);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, NoBlackoutPeriods, 85);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metrics.LikelihoodPercentage, Is.Zero);
                Assert.That(metrics.WhenDistribution, Is.Not.Empty);
                Assert.That(DateAt(metrics, 85), Is.EqualTo(Clock.TodayAsUtcMidnight.AddDays(50)));
            }
        }

        [Test]
        public void CalculateMetrics_ANonWorkingDayBeforeTheDeliveryDate_LeavesOneDayLessToFinishIn()
        {
            var delivery = DeliveryOn(
                Clock.TodayAsUtcMidnight.AddDays(TargetDay),
                FeatureFor([new Row(TeamNamed(1, "Alpha"), 3, new Dictionary<int, int> { { TargetDay - 1, 60 }, { TargetDay, 30 }, { TailDay, 10 } })]));
            var aDayOff = Clock.Today.AddDays(3);

            var metrics = ContentsOfADelivery.Of(delivery).Metrics(Clock.Today, [new BlackoutPeriod(aDayOff, aDayOff, "Company day")], 85);

            Assert.That(metrics.LikelihoodPercentage, Is.EqualTo(60).Within(0.001));
        }

        [Test]
        public void CalculateMetrics_OneFeatureRestsOnTooLittleHistory_ReportsInsufficientData()
        {
            var enough = FeatureFor([new Row(TeamNamed(1, "Alpha"), 3, NinetyPercentByTargetDay)]);
            var tooLittle = FeatureFor([new Row(TeamNamed(2, "Beta"), 3, NinetyPercentByTargetDay)]);
            ForecastsArrangedForTheFeatures.Of(tooLittle).ReplaceCompletion(
                [new WhenForecast(NinetyPercentByTargetDay) { TeamId = 2, NumberOfItems = 3, HasSufficientData = false }]);

            var mixed = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), enough, tooLittle);
            var allEnough = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), enough);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ContentsOfADelivery.Of(mixed).Metrics(Clock.Today, NoBlackoutPeriods, 70).HasSufficientData, Is.False);
                Assert.That(ContentsOfADelivery.Of(allEnough).Metrics(Clock.Today, NoBlackoutPeriods, 70).HasSufficientData, Is.True);
            }
        }

        [Test]
        public void TeamsWithoutForecast_SeveralTeamsAcrossFeatures_NamesThemInAlphabeticalOrder()
        {
            var first = FeatureFor([new Row(TeamNamed(1, "Zeta"), 3, null)]);
            var second = FeatureFor([new Row(TeamNamed(2, "Alpha"), 3, null)]);

            var delivery = DeliveryOn(Clock.TodayAsUtcMidnight.AddDays(TargetDay), first, second);

            Assert.That(NamesOfTheTeams.Of(teamsOfTheTest).NamesOf(ContentsOfADelivery.Of(delivery).LeafUnitsWithoutForecast()), Is.EqualTo(ExpectedTeamsInOrder));
        }

        private static DateTime DateAt(DeliveryMetricsProjection metrics, int percentile)
        {
            return metrics.WhenDistribution.Single(entry => entry.Percentile == percentile).ExpectedDate;
        }

        private Delivery DeliveryOn(DateTime date, params Feature[] features)
        {
            var delivery = new Delivery { Id = 1, Name = "Q3 Launch", Date = date };

            delivery.Hold(features);

            return delivery;
        }

        private Team TeamNamed(int id, string name)
        {
            var team = new Team { Id = id, Name = name };
            teamsOfTheTest.Add(team);
            teamsOfTheTest.Add(team);
            return team;
        }

        private Feature UnforecastableFeature(int teamId, string teamName)
        {
            var team = TeamNamed(teamId, teamName);
            var feature = new Feature([(team, 3, 3)]) { Id = Interlocked.Increment(ref lastFeatureId) };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast([]) { TeamId = team.Id, HasSufficientData = true }]);

            return feature;
        }

        private static int lastFeatureId;

        private static Feature FeatureFor(List<Row> rows)
        {
            // Each Feature has an id of its own, as it does once stored: the forecasts are answered by id.
            var feature = new Feature(rows.Select(row => (row.Team, row.Remaining, row.Remaining + 3))) { Id = Interlocked.Increment(ref lastFeatureId) };

            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion(rows
                .Where(row => row.Histogram is not null)
                .Select(row => new WhenForecast(row.Histogram!)
                {
                    TeamId = row.Team.Id,
                    NumberOfItems = row.Remaining,
                    HasSufficientData = true,
                }));

            return feature;
        }

        private sealed record Row(Team Team, int Remaining, Dictionary<int, int>? Histogram);
    }
}
