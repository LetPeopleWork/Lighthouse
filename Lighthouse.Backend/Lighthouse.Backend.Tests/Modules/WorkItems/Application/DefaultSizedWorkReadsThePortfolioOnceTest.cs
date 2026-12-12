using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// A refresh that gives default-sized Features their work reads the Portfolio's Features and the Teams once
    /// for the whole pass, however many Features it sizes, and shares each leftover item with the Teams in the
    /// order their work first shows up over the Portfolio's Features.
    /// </summary>
    [TestFixture]
    public class DefaultSizedWorkReadsThePortfolioOnceTest
    {
        private const int AmountThatDoesNotDivideByTwoTeams = 5;

        [Test]
        public async Task A_refresh_reads_the_Features_and_the_Teams_as_often_for_many_default_sized_Features_as_for_one()
        {
            var forOne = await new Refresh().WithDefaultSizedFeatures(1).IsRun();
            var forMany = await new Refresh().WithDefaultSizedFeatures(6).IsRun();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forMany.ReadsOfThePortfolioFeatures, Is.EqualTo(forOne.ReadsOfThePortfolioFeatures),
                    "Sizing 6 Features by the default should read the Portfolio's Features as often as sizing 1 does, because the pass holds them once. Read them once before the Features are sized, not once per Feature.");
                Assert.That(forMany.ReadsOfAllTeams, Is.EqualTo(forOne.ReadsOfAllTeams),
                    "Sizing 6 Features by the default should read all Teams as often as sizing 1 does, because the Teams do not change within the pass. Read them once, not once per Feature.");
            }
        }

        [Test]
        public async Task A_leftover_item_of_a_default_sized_Feature_goes_to_the_Team_whose_work_shows_up_first_in_the_Portfolio()
        {
            var refresh = new Refresh().WithTeamsStoredAs("Atlantic", "Pacific")
                .WithAFeatureWhoseWorkShowsUpFirstFor("Pacific", then: "Atlantic")
                .WithDefaultSizedFeatures(1, size: AmountThatDoesNotDivideByTwoTeams);

            var run = await refresh.IsRun();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(run.TotalWorkOfTheDefaultSizedFeature("Pacific"), Is.EqualTo(3),
                    "Pacific should get the leftover item of the 5 default items, because its work shows up first over the Portfolio's Features. Order the involved Teams by where their work first appears, not by how the Teams are stored.");
                Assert.That(run.TotalWorkOfTheDefaultSizedFeature("Atlantic"), Is.EqualTo(2),
                    "Atlantic should get 2 of the 5 default items, because Pacific's work shows up before its own. Share the remainder starting with the Team that appears first.");
            }
        }

        [Test]
        public async Task A_Team_that_got_default_work_earlier_in_the_pass_shares_in_the_next_default_sized_Feature()
        {
            var refresh = new Refresh().WithTeamsStoredAs("Atlantic", "Pacific")
                .WithDefaultSizedFeatureOwnedBy("Pacific")
                .WithDefaultSizedFeatures(1, size: AmountThatDoesNotDivideByTwoTeams);

            var run = await refresh.IsRun();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(run.TotalWorkOfTheDefaultSizedFeature("Pacific"), Is.EqualTo(AmountThatDoesNotDivideByTwoTeams),
                    "The Feature without an owner should give all 5 default items to Pacific, because Pacific is the only Team with work over the Portfolio once the owned Feature has been sized. Count work given earlier in the same pass.");
                Assert.That(run.TotalWorkOfTheDefaultSizedFeature("Atlantic"), Is.Zero,
                    "Atlantic should get no default items, because no work of Atlantic shows up over the Portfolio's Features.");
            }
        }

        private sealed record Reads(int ReadsOfThePortfolioFeatures, int ReadsOfAllTeams, IReadOnlyList<Feature> Features, IReadOnlyList<Team> Teams)
        {
            public int TotalWorkOfTheDefaultSizedFeature(string teamName)
            {
                var team = Teams.Single(candidate => candidate.Name == teamName);
                var sized = Features.First(feature => feature.IsUsingDefaultFeatureSize && feature.ReferenceId.StartsWith(Refresh.TheDefaultSizedPrefix, StringComparison.Ordinal));
                return sized.FeatureWork.Where(work => work.TeamId == team.Id).Sum(work => work.TotalWorkItems);
            }
        }

        private sealed class Refresh
        {
            public const string TheDefaultSizedPrefix = "default-";
            private const int TheOwnerField = 1;

            private readonly List<Team> teams = [];
            private readonly List<WorkItem> workItems = [];
            private readonly List<Feature> features = [];
            private readonly Portfolio portfolio = new() { Id = 100, Name = "Ocean", InfersDefaultFeatureSize = true, UpdateTime = DateTime.UtcNow };
            private int ids;

            public Refresh()
            {
                portfolio.WorkItemTypes.Add("Feature");
                portfolio.StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
                WithTeamsStoredAs("Atlantic", "Pacific");
            }

            public Refresh WithTeamsStoredAs(params string[] names)
            {
                teams.Clear();
                foreach (var name in names)
                {
                    var team = new Team { Name = name, Id = ids++ };
                    team.WorkItemTypes.Add("User Story");
                    team.StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
                    teams.Add(team);
                }

                return this;
            }

            public Refresh WithAFeatureWhoseWorkShowsUpFirstFor(string firstTeam, string then)
            {
                features.Add(new Feature { ReferenceId = "real", State = "Active", StateCategory = StateCategories.Doing });
                foreach (var teamName in new[] { firstTeam, then })
                {
                    var team = teams.Single(candidate => candidate.Name == teamName);
                    workItems.Add(new WorkItem
                    {
                        Id = ids++,
                        ReferenceId = $"child-{teamName}",
                        ParentReferenceId = "real",
                        StateCategory = StateCategories.Doing,
                        Team = team,
                        TeamId = team.Id,
                    });
                }

                return this;
            }

            public Refresh WithDefaultSizedFeatureOwnedBy(string teamName)
            {
                portfolio.OwnFeatureOwnerField(TheOwnerField);
                features.Add(new Feature { ReferenceId = "owned", AdditionalFieldValues = { [TheOwnerField] = teamName } });
                return this;
            }

            public Refresh WithDefaultSizedFeatures(int count, int size = 4)
            {
                portfolio.DefaultAmountOfWorkItemsPerFeature = size;
                for (var index = 0; index < count; index++)
                {
                    features.Add(new Feature { ReferenceId = $"{TheDefaultSizedPrefix}{index}" });
                }

                return this;
            }

            public async Task<Reads> IsRun()
            {
                var workItemRepository = new Mock<IWorkItemRepository>();
                workItemRepository
                    .Setup(repository => repository.ItemsOfTeam(It.IsAny<int>()))
                    .Returns((int teamId) => workItems.Where(item => item.TeamId == teamId).ToList());
                workItemRepository
                    .Setup(repository => repository.ItemsWithParent(It.IsAny<string>()))
                    .Returns((string parent) => workItems.Where(item => item.ParentReferenceId == parent).ToList());
                var teamRepository = new Mock<IRepository<Team>>();
                teamRepository.Setup(repository => repository.GetAll()).Returns(() => teams);
                var connector = new Mock<IWorkTrackingConnector>();
                connector.As<IFeatureSource>()
                    .Setup(source => source.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(features);
                var featureRepository = new Mock<IFeatureRepository>();
                featureRepository.HoldsWhatTheRefreshAdds();

                var service = new WorkItemRefreshTestBuilder()
                    .WithConnector(connector.Object)
                    .WithFeatureRepository(featureRepository.Object)
                    .WithWorkItemRepository(workItemRepository.Object)
                    .WithTeamRepository(teamRepository.Object)
                    .WithDefaultSizeGuessStore(new SizeGuessFromTheColumns(_ => portfolio))
                    .BuildPortfolioRefresh();

                await service.UpdateFeaturesForPortfolio(portfolio.OnItsConnection());

                return new Reads(
                    featureRepository.Invocations.Count(call => call.Method.Name == nameof(IFeatureRepository.EveryFeatureOfPortfolio)),
                    teamRepository.Invocations.Count(call => call.Method.Name == nameof(IRepository<Team>.GetAll)),
                    featureRepository.TheFeaturesAddedFor(portfolio.Id),
                    teams);
            }
        }
    }
}
