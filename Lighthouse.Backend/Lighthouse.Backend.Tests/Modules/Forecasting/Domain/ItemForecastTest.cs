using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Domain
{
    [TestFixture]
    public class ItemForecastTest
    {
        private static readonly string[] TeamWithoutThroughput = ["No Throughput"];
        private static readonly string[] TheNewlySyncedTeam = ["Beta"];
        private static readonly string[] ContributingTeam = ["Contributing"];

        [Test]
        public void None_AnswersWhatAnItemWithoutRowsAnswers()
        {
            var team = new Team { Id = 1, Name = "Team" };
            var subject = ItemForecast.None(5);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.WhenWorkBegins().Source, Is.EqualTo(StartDateSource.Unknown));
                Assert.That(subject.CompletionForecastFor(team), Is.Null);
                Assert.That(subject.StartForecastFor(team), Is.Null);
                Assert.That(subject.Completion().TotalTrials, Is.Zero);
            }
        }

        [Test]
        public void Completion_FoldsEveryRowIntoOneDistribution()
        {
            var team = new Team { Id = 1, Name = "Team" };
            var subject = AnItemWith([AsJustForecast(team, 10)], []);

            Assert.That(subject.Completion().TotalTrials, Is.EqualTo(10));
        }

        [Test]
        public void LikelihoodFor_ReadsTheFoldedDistribution()
        {
            var team = new Team { Id = 1, Name = "Team" };
            var subject = AnItemWith([AsJustForecast(team, 10)], []);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.LikelihoodFor(9), Is.Zero);
                Assert.That(subject.LikelihoodFor(10), Is.EqualTo(100));
            }
        }

        [Test]
        public void WhenWorkBegins_TheItemsOwnRowHasRuns_ReportsWhatTheSimulationExpects()
        {
            var subject = AnItemWith([], [new StartForecast(new Dictionary<int, int> { [4] = 10 }, null, DateTime.UtcNow)]);

            var start = subject.WhenWorkBegins();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(start.Source, Is.EqualTo(StartDateSource.Forecast));
                Assert.That(start.Forecast!.GetProbability(85), Is.EqualTo(4));
            }
        }

        [Test]
        public void WhenWorkBegins_TheDistributionHasNoRunsBehindIt_IsNotAnAnswer()
        {
            var subject = AnItemWith([], [new StartForecast(new Dictionary<int, int>(), null, DateTime.UtcNow)]);

            Assert.That(subject.WhenWorkBegins().Source, Is.EqualTo(StartDateSource.Unknown));
        }

        [Test]
        public void WhenWorkBegins_OnlyPerTeamRows_HasNoAnswerOfItsOwn()
        {
            var subject = AnItemWith([], [new StartForecast(new Dictionary<int, int> { [4] = 10 }, DateTime.UtcNow) { TeamId = 1 }]);

            Assert.That(subject.WhenWorkBegins().Source, Is.EqualTo(StartDateSource.Unknown));
        }

        [Test]
        public void TheForecastsForOneTeam_AreFoundByThatTeam()
        {
            var team = new Team { Id = 7, Name = "Team" };
            var other = new Team { Id = 8, Name = "Other" };
            var subject = AnItemWith([], [new StartForecast(new Dictionary<int, int> { [3] = 10 }, team, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.StartForecastFor(team)!.GetProbability(85), Is.EqualTo(3));
                Assert.That(subject.StartForecastFor(other), Is.Null);
            }
        }

        [Test]
        public void ATeamWithNothingMeasured_HasNoForecastAtEitherEnd()
        {
            var team = new Team { Id = 7, Name = "Never delivered" };
            var subject = AnItemWith(
                [new WhenForecast(new SimulationResult(team, new Feature(team, 5), 5), DateTime.UtcNow)],
                [new StartForecast(new Dictionary<int, int>(), team, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.CompletionForecastFor(team), Is.Null);
                Assert.That(subject.StartForecastFor(team), Is.Null);
            }
        }

        [Test]
        public void TheCompletionForecastForOneTeam_IsFoundByEitherTheTeamOrItsId()
        {
            var team = new Team { Id = 7, Name = "Team" };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(AnItemWith([AsJustForecast(team, 4)], []).CompletionForecastFor(team), Is.Not.Null, "found through the team itself");
                Assert.That(AnItemWith([new WhenForecast(ASimulationFinishingOn(6), DateTime.UtcNow) { TeamId = team.Id, Team = null }], []).CompletionForecastFor(team), Is.Not.Null, "and through its id alone");
            }
        }

        [Test]
        public void LeafUnitsWithoutForecast_ATeamWithoutThroughput_IsNamed()
        {
            var forecasting = new Team { Id = 1, Name = "Forecasting" };
            var withoutThroughput = new Team { Id = 2, Name = "No Throughput" };
            var subject = AnItemWith([ForecastFor(forecasting, new Dictionary<int, int> { { 5, 100 } }), ForecastFor(withoutThroughput, [])], []);

            var units = new Feature([(forecasting, 3, 3), (withoutThroughput, 2, 2)]).FeatureWork;

            Assert.That(subject.LeafUnitsWithoutForecast(units).Select(t => t.Name), Is.EqualTo(TeamWithoutThroughput));
        }

        [Test]
        public void LeafUnitsWithoutForecast_ARowCarryingOnlyATeamId_ResolvesTheTeamFromTheUnits()
        {
            var withoutThroughput = new Team { Id = 7, Name = "No Throughput" };
            var subject = AnItemWith([new WhenForecast([]) { TeamId = withoutThroughput.Id }], []);

            var units = new Feature([(withoutThroughput, 2, 2)]).FeatureWork;

            Assert.That(subject.LeafUnitsWithoutForecast(units).Select(t => t.Name), Is.EqualTo(TeamWithoutThroughput));
        }

        [Test]
        public void LeafUnitsWithoutForecast_NoRemainingWork_IsEmptyEvenThoughNothingWasSimulated()
        {
            var done = new Team { Id = 1, Name = "Done" };
            var subject = AnItemWith([ForecastFor(done, [])], []);

            var units = new Feature([(done, 0, 3)]).FeatureWork;

            Assert.That(subject.LeafUnitsWithoutForecast(units), Is.Empty);
        }

        [Test]
        public void LeafUnitsWithoutForecast_APairWithRemainingWorkAndNoRow_IsNamed()
        {
            var alpha = new Team { Id = 1, Name = "Alpha" };
            var beta = new Team { Id = 2, Name = "Beta" };
            var subject = AnItemWith([ForecastFor(alpha, new Dictionary<int, int> { { 10, 10000 } })], []);

            var units = new Feature([(alpha, 3, 5), (beta, 3, 3)]).FeatureWork;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.LeafUnitsWithoutForecast(units).Select(team => team.Name), Is.EqualTo(TheNewlySyncedTeam));
                Assert.That(subject.HasForecastRowFor(units[0]), Is.True);
                Assert.That(subject.HasForecastRowFor(units[1]), Is.False);
            }
        }

        [Test]
        public void Replace_CalledAgain_ReplacesTheRowsAndPointsThemAtTheItem()
        {
            var team = new Team { Id = 1, Name = "Team" };
            var subject = AnItemWith([], []);

            subject.ReplaceCompletion([ForecastFor(team, [])]);
            var latest = ForecastFor(team, new Dictionary<int, int> { { 5, 100 } });
            subject.ReplaceCompletion([latest]);
            subject.ReplaceStarts([new StartForecast(new Dictionary<int, int> { [9] = 10 }, null, DateTime.UtcNow)]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.Completion().TotalTrials, Is.EqualTo(100));
                Assert.That(latest.FeatureId, Is.EqualTo(subject.ItemId));
                Assert.That(subject.WhenWorkBegins().Forecast!.GetProbability(85), Is.EqualTo(9));
            }
        }

        [Test]
        public void LeafUnitsWithoutForecast_ARowNamingNoTeamOfTheItem_LeavesTheContributingTeamUnforecast()
        {
            var contributing = new Team { Id = 1, Name = "Contributing" };
            var subject = AnItemWith([new WhenForecast([]) { TeamId = 999 }], []);

            var units = new Feature([(contributing, 2, 2)]).FeatureWork;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.LeafUnitsWithoutForecast(units).Select(team => team.Name), Is.EqualTo(ContributingTeam));
                Assert.That(subject.CanBeForecast(units), Is.False);
            }
        }

        [Test]
        public void LeafUnitsWithoutForecast_APairWithNoRemainingWorkAndNoRow_IsNotNamed()
        {
            var alpha = new Team { Id = 1, Name = "Alpha" };
            var beta = new Team { Id = 2, Name = "Beta" };
            var subject = AnItemWith([ForecastFor(beta, new Dictionary<int, int> { { 10, 10000 } })], []);

            var units = new Feature([(alpha, 0, 5), (beta, 3, 5)]).FeatureWork;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.LeafUnitsWithoutForecast(units), Is.Empty);
                Assert.That(subject.CanBeForecast(units), Is.True);
            }
        }

        [Test]
        public void ReplaceCompletion_CalledAgain_ReplacesTheRowsRatherThanAddingToThem()
        {
            var team = new Team { Id = 1, Name = "Team" };
            var subject = AnItemWith([], []);
            var units = new Feature([(team, 3, 3)]).FeatureWork;

            subject.ReplaceCompletion([ForecastFor(team, [])]);
            subject.ReplaceCompletion([ForecastFor(team, new Dictionary<int, int> { { 5, 100 } })]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(subject.CanBeForecast(units), Is.True);
                Assert.That(subject.CompletionRowOf(team.Id)!.TotalTrials, Is.EqualTo(100));
            }
        }

        [Test]
        public void ReplaceStarts_CalledAgain_ReplacesWhatWasThereRatherThanAddingToIt()
        {
            var subject = AnItemWith([], []);

            subject.ReplaceStarts([new StartForecast(new Dictionary<int, int> { [4] = 10 }, null, DateTime.UtcNow)]);
            subject.ReplaceStarts([new StartForecast(new Dictionary<int, int> { [9] = 10 }, null, DateTime.UtcNow)]);

            Assert.That(subject.WhenWorkBegins().Forecast!.GetProbability(85), Is.EqualTo(9));
        }

        private static ItemForecast AnItemWith(List<WhenForecast> completion, List<StartForecast> starts)
            => new(42, completion, starts);

        private static WhenForecast ForecastFor(Team team, Dictionary<int, int> histogram)
            => new(histogram) { Team = team, TeamId = team.Id, HasSufficientData = true };

        private static WhenForecast AsJustForecast(Team team, int day)
            => new(ASimulationFinishingOn(day), DateTime.UtcNow) { TeamId = team.Id, Team = team };

        private static SimulationResult ASimulationFinishingOn(int day)
        {
            var simulation = new SimulationResult();
            simulation.SimulationResults[day] = 10;

            return simulation;
        }
    }
}
