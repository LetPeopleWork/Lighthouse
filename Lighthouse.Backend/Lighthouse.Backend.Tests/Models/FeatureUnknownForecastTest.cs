using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Models
{
    // A Feature whose Team has no usable throughput has no completion forecast. An empty histogram still
    // answers with a number when it is asked for a likelihood, so a check of its own has to say that there is none.
    public class FeatureUnknownForecastTest
    {
        private readonly List<Team> teamsOfTheTest = [];

        [SetUp]
        public void ForgetTheTeamsOfThePreviousTest() => teamsOfTheTest.Clear();

        // CA1861: inline arrays in NUnit assertions are new-code Sonar violations.
        private static readonly string[] TeamWithoutThroughput = ["No Throughput"];

        private static readonly string[] ContributingTeam = ["Contributing"];

        private static readonly DateOnly Today = new(2026, 7, 28);
        private static readonly DateTime TargetDate = new(2026, 8, 28, 0, 0, 0, DateTimeKind.Utc);

        [Test]
        public void CanBeForecast_ContributingTeamHasNoThroughput_IsFalse()
        {
            var subject = FeatureWithUnforecastableTeam();

            Assert.That(ForecastsArrangedForTheFeatures.Of(subject).CanBeForecast(subject.FeatureWork), Is.False);
        }

        [Test]
        public void GetLikelhoodForDate_ContributingTeamHasNoThroughput_IsNotHundred()
        {
            var subject = FeatureWithUnforecastableTeam();

            var likelihood = ForecastsArrangedForTheFeatures.Of(subject).LikelihoodOn(TargetDate, Today, [], subject.FeatureWork);

            Assert.That(likelihood, Is.Not.EqualTo(100));
        }

        [Test]
        public void TeamsWithoutForecast_NamesTheTeamThatCouldNotBeForecast()
        {
            var subject = FeatureWithUnforecastableTeam();

            Assert.That(ForecastsArrangedForTheFeatures.Of(subject).LeafUnitsWithoutForecast(subject.FeatureWork).Select(NamesOfTheTeams.Of(teamsOfTheTest).NameOf), Is.EqualTo(TeamWithoutThroughput));
        }

        [Test]
        public void CanBeForecast_EveryContributingTeamHasThroughput_IsTrue()
        {
            var forecasting = new Team { Id = 1, Name = "Forecasting" };
            teamsOfTheTest.Add(forecasting);
            var subject = new Feature([(forecasting, 3, 3)]);
            ForecastsArrangedForTheFeatures.Of(subject).ReplaceCompletion([ForecastFor(forecasting, new Dictionary<int, int> { { 5, 100 } })]);

            Assert.That(ForecastsArrangedForTheFeatures.Of(subject).CanBeForecast(subject.FeatureWork), Is.True);
        }

        [Test]
        public void CanBeForecast_NoRemainingWork_IsTrueEvenThoughNothingWasSimulated()
        {
            // A finished Feature has no trials either: its forecast only says "day 0". That is a fact and must not be mistaken for
            // "cannot be forecast".
            var done = new Team { Id = 1, Name = "Done" };
            teamsOfTheTest.Add(done);
            var subject = new Feature([(done, 0, 3)]);
            ForecastsArrangedForTheFeatures.Of(subject).ReplaceCompletion([ForecastFor(null, new Dictionary<int, int> { { 0, 0 } })]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).CanBeForecast(subject.FeatureWork), Is.True);
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).LikelihoodOn(TargetDate, Today, [], subject.FeatureWork), Is.EqualTo(100));
            }
        }

        [Test]
        public void HasSufficientData_ContributingTeamHasNoThroughput_StaysFalse()
        {
            // The two signals are separate: one says there is no forecast, the other that it rests on little history.
            var subject = FeatureWithUnforecastableTeam();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).Completion().HasSufficientData, Is.False);
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).CanBeForecast(subject.FeatureWork), Is.False);
            }
        }

        [Test]
        public void CanBeForecast_NoRemainingWorkButATeamForecastCarriesNoTrials_IsStillTrue()
        {
            // The exemption is about remaining work, not about who owns the empty forecast: a finished
            // feature can still carry a stale per-team forecast with no trials.
            var done = new Team { Id = 1, Name = "Done" };
            teamsOfTheTest.Add(done);
            var subject = new Feature([(done, 0, 3)]);
            ForecastsArrangedForTheFeatures.Of(subject).ReplaceCompletion([ForecastFor(done, [])]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).CanBeForecast(subject.FeatureWork), Is.True);
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).LeafUnitsWithoutForecast(subject.FeatureWork), Is.Empty);
            }
        }

        [Test]
        public void TeamsWithoutForecast_ForecastCarriesOnlyATeamId_ResolvesTheTeamFromTheFeature()
        {
            // Forecasts loaded from EF need not have the Team navigation populated.
            var withoutThroughput = new Team { Id = 7, Name = "No Throughput" };
            teamsOfTheTest.Add(withoutThroughput);
            var subject = new Feature([(withoutThroughput, 2, 2)]);

            var forecast = new WhenForecast([]) { TeamId = withoutThroughput.Id };
            ForecastsArrangedForTheFeatures.Of(subject).ReplaceCompletion([forecast]);

            Assert.That(ForecastsArrangedForTheFeatures.Of(subject).LeafUnitsWithoutForecast(subject.FeatureWork).Select(NamesOfTheTeams.Of(teamsOfTheTest).NameOf), Is.EqualTo(TeamWithoutThroughput));
        }

        [Test]
        public void TeamsWithoutForecast_ForecastMatchesNoTeamOnTheFeature_LeavesTheContributingTeamUnforecast()
        {
            // The row names nobody on this Feature, so the Team that has the work has no row at all. Reading the Feature as
            // forecastable would be a certainty nothing supports.
            var contributing = new Team { Id = 1, Name = "Contributing" };
            teamsOfTheTest.Add(contributing);
            var subject = new Feature([(contributing, 2, 2)]);

            ForecastsArrangedForTheFeatures.Of(subject).ReplaceCompletion([new WhenForecast([]) { TeamId = 999 }]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).LeafUnitsWithoutForecast(subject.FeatureWork).Select(NamesOfTheTeams.Of(teamsOfTheTest).NameOf), Is.EqualTo(ContributingTeam));
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).CanBeForecast(subject.FeatureWork), Is.False);
            }
        }

        [Test]
        public void SetFeatureForecasts_CalledAgain_ReplacesTheForecastsRatherThanAddingToThem()
        {
            // A stale forecast left behind would keep a team in TeamsWithoutForecast after its
            // throughput arrived, so the feature would stay un-forecastable forever.
            var team = new Team { Id = 1, Name = "Team" };
            teamsOfTheTest.Add(team);
            var subject = new Feature([(team, 3, 3)]);

            ForecastsArrangedForTheFeatures.Of(subject).ReplaceCompletion([ForecastFor(team, [])]);
            ForecastsArrangedForTheFeatures.Of(subject).ReplaceCompletion([ForecastFor(team, new Dictionary<int, int> { { 5, 100 } })]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ForecastsArrangedForTheFeatures.CompletionRowsOf(subject), Has.Count.EqualTo(1));
                Assert.That(ForecastsArrangedForTheFeatures.Of(subject).CanBeForecast(subject.FeatureWork), Is.True);
            }
        }

        private Feature FeatureWithUnforecastableTeam()
        {
            var forecasting = new Team { Id = 1, Name = "Forecasting" };
            teamsOfTheTest.Add(forecasting);
            var withoutThroughput = new Team { Id = 2, Name = "No Throughput" };
            teamsOfTheTest.Add(withoutThroughput);

            var feature = new Feature([(forecasting, 3, 3), (withoutThroughput, 2, 2)]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([
                ForecastFor(forecasting, new Dictionary<int, int> { { 5, 100 } }),
                ForecastFor(withoutThroughput, [], hasSufficientData: false),
            ]);

            return feature;
        }

        private static WhenForecast ForecastFor(Team? team, Dictionary<int, int> histogram, bool hasSufficientData = true)
        {
            return new WhenForecast(histogram)
            {
                TeamId = team?.Id,
                HasSufficientData = hasSufficientData,
            };
        }
    }
}
