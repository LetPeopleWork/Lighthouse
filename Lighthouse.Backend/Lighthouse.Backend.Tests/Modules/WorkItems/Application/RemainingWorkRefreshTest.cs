using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// One refresh of the remaining work of a Portfolio, asked directly with the Features, Work Items and Teams
    /// it reads, for the decisions the Work Item service scenarios do not reach.
    /// </summary>
    [TestFixture]
    public class RemainingWorkRefreshTest
    {
        [Test]
        public async Task A_refresh_saves_the_Features_it_changed()
        {
            var ocean = new Ocean().WithATeam("Atlantic").WithADefaultSizedFeature("F-1", size: 4);

            await ocean.IsRefreshed();

            ocean.Features.Verify(repository => repository.Save(), Times.Once,
                "The refresh should save once, after it has changed the Features. Save the Features the pass changed.");
        }

        [Test]
        public async Task A_Feature_in_an_override_state_whose_real_work_equals_the_default_size_keeps_its_real_work()
        {
            var ocean = new Ocean().WithATeam("Atlantic");
            var feature = ocean.WithAFeatureInOverrideStateWithRealWork("F-1", state: "Review", items: 3, defaultSize: 3);

            await ocean.IsRefreshed();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(feature.IsUsingDefaultFeatureSize, Is.False,
                    "Feature F-1 should not be sized by the default, because its 3 real Work Items already reach the default size of 3. Give the default size only to a Feature with fewer real Work Items than the default.");
                Assert.That(feature.FeatureWork.Sum(work => work.TotalWorkItems), Is.EqualTo(3));
            }
        }

        [Test]
        public async Task Default_work_goes_to_every_Team_when_no_Team_that_holds_work_is_known_any_more()
        {
            var ocean = new Ocean().WithATeam("Atlantic");
            ocean.WithAFeatureWorkedOnByATeamNobodyKnowsAnyMore("F-1", unknownTeamId: 77);
            ocean.WithADefaultSizedFeature("F-2", size: 4);

            await ocean.IsRefreshed();
            var sized = ocean.FeatureWithReference("F-2");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sized.FeatureWork.Sum(work => work.TotalWorkItems), Is.EqualTo(4),
                    "Feature F-2 should carry its 4 default items, because the Team that worked on F-1 is gone and the known Teams share it. Fall back to all Teams when none of the involved ones is known.");
                Assert.That(sized.FeatureWork.Single().TeamId, Is.EqualTo(ocean.TeamIdOf("Atlantic")));
            }
        }

        [Test]
        public async Task A_default_sized_Feature_with_no_Team_to_give_work_to_is_reported_as_a_warning()
        {
            var ocean = new Ocean().WithADefaultSizedFeature("F-1", size: 4);

            await ocean.IsRefreshed();

            Assert.That(ocean.Log.Warnings, Has.Count.EqualTo(1).And.One.Contains("No teams available for extrapolation of feature F-1 in portfolio Ocean"),
                "The refresh should tell the operator that Feature F-1 got no work, because no Team could take it. Log a warning naming the Feature and the Portfolio.");
        }

        private sealed class Ocean
        {
            private readonly List<Team> teams = [];
            private readonly List<Feature> features = [];
            private readonly List<WorkItem> workItems = [];
            private readonly Portfolio portfolio = new()
            {
                Id = 100,
                Name = "Ocean",
                InfersDefaultFeatureSize = true,
            };

            public Ocean()
            {
                Features = new Mock<IFeatureRepository>();
                Features.Setup(repository => repository.EveryFeatureOfPortfolio(100)).Returns(() => features);
                Log = new RecordingLogger<RemainingWorkRefresh>();
            }

            public Mock<IFeatureRepository> Features { get; }

            public RecordingLogger<RemainingWorkRefresh> Log { get; }

            public Ocean WithATeam(string name)
            {
                teams.Add(new Team { Id = teams.Count + 1, Name = name });
                return this;
            }

            public int TeamIdOf(string name) => teams.Single(team => team.Name == name).Id;

            public Ocean WithADefaultSizedFeature(string reference, int size)
            {
                portfolio.DefaultAmountOfWorkItemsPerFeature = size;
                features.Add(new Feature { ReferenceId = reference, Name = reference });
                return this;
            }

            public Feature FeatureWithReference(string reference) => features.Single(feature => feature.ReferenceId == reference);

            public Feature WithAFeatureInOverrideStateWithRealWork(string reference, string state, int items, int defaultSize)
            {
                portfolio.DefaultAmountOfWorkItemsPerFeature = defaultSize;
                portfolio.OverrideRealChildCountStates = [state];
                var feature = new Feature { ReferenceId = reference, Name = reference, State = state };
                features.Add(feature);
                for (var index = 0; index < items; index++)
                {
                    workItems.Add(new WorkItem { ReferenceId = $"{reference}-{index}", ParentReferenceId = reference, StateCategory = StateCategories.Doing, Team = teams[0], TeamId = teams[0].Id });
                }

                return feature;
            }

            public void WithAFeatureWorkedOnByATeamNobodyKnowsAnyMore(string reference, int unknownTeamId)
            {
                features.Add(new Feature { ReferenceId = reference, Name = reference });
                var gone = new Team { Id = unknownTeamId, Name = "Gone" };
                workItems.Add(new WorkItem { ReferenceId = $"{reference}-1", ParentReferenceId = reference, StateCategory = StateCategories.Doing, Team = gone, TeamId = gone.Id });
            }

            public async Task IsRefreshed()
            {
                var items = new Mock<IWorkItemRepository>();
                items
                    .Setup(repository => repository.ItemsWithParent(It.IsAny<string>()))
                    .Returns((string parent) => workItems.Where(item => item.ParentReferenceId == parent).ToList());
                var units = new Mock<IUnitReader>();
                units.Setup(reader => reader.AllTeams()).Returns(() => teams);
                var sizing = new DefaultFeatureSize(
                    Mock.Of<ILogger<DefaultFeatureSize>>(),
                    new FakeLighthouseClock(new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero)),
                    new UpdateCancellationContext(),
                    new SizeGuessFromTheColumns(_ => portfolio),
                    Mock.Of<IPortfolioMetricsService>());
                var refresh = new RemainingWorkRefresh(Log, Features.Object, items.Object, units.Object, sizing);

                await refresh.UpdateRemainingWorkForPortfolio(
                    portfolio,
                    new Lazy<PortfolioOnItsConnection?>(() => new PortfolioOnItsConnection(portfolio, new WorkTrackingSystemConnection())));
            }
        }
    }
}
