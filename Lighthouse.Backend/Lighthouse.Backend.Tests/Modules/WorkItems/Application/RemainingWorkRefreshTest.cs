using System.Globalization;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using System.Text.Json;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Platform.Host;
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
    public class RemainingWorkRefreshTest : WorkItemRefreshScenarios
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

        [Test]
        [TestCase("Analysis in Progress", 2, 42, 42)]
        [TestCase("Analysis Done", 7, 42, 7)]
        public async Task UpdateFeaturesForProject_HasRemainingWork_InStateToOverrideRealWork_UsesDefaultItems(string featureState, int remainingWork, int defaultWork, int expectedWork)
        {
            var team = CreateTeam();
            var project = CreatePortfolio();

            project.DefaultAmountOfWorkItemsPerFeature = defaultWork;
            project.OverrideRealChildCountStates.Add("Analysis in Progress");

            var feature1 = new Feature(team, 2) { ReferenceId = "12", State = featureState };
            var feature2 = new Feature(team, 2) { ReferenceId = "1337" };

            SetupWorkForFeature(feature1, 10, remainingWork, team);
            SetupWorkForFeature(feature2, 15, 12, team);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(2));

                var feature = FeaturesHeldBy(project)[0];

                var isDefault = defaultWork == expectedWork;
                Assert.That(feature.IsUsingDefaultFeatureSize, Is.EqualTo(isDefault));
                Assert.That(feature.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(expectedWork));
            }
        }

        [Test]
        [TestCase(10, 20, 10)]
        [TestCase(0, 10, 0)]
        [TestCase(10, 10, 10)]
        [TestCase(0, 0, 0)]
        public async Task UpdateFeaturesForProject_IsInDoneState_DoesNotUsesDefaultItems(int remainingWork, int totalWork, int expectedWork)
        {
            var team = CreateTeam();
            var project = CreatePortfolio();


            project.DoneStates.Clear();
            project.DoneStates.Add("Done");

            project.DefaultAmountOfWorkItemsPerFeature = 42;

            var feature = new Feature(team, remainingWork) { ReferenceId = "12", State = "Done", StateCategory = StateCategories.Done };
            SetupWorkForFeature(feature, totalWork, remainingWork, team);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(1));

                var featureToVerify = FeaturesHeldBy(project)[0];

                Assert.That(featureToVerify.IsUsingDefaultFeatureSize, Is.False);
                Assert.That(featureToVerify.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(expectedWork));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_HasRemainingWork_InStateToOverrideRealWork_ItemWasMovedBack_UsesDefaultItems()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();


            project.DefaultAmountOfWorkItemsPerFeature = 7;
            project.OverrideRealChildCountStates.Add("Analysis in Progress");

            var feature1 = new Feature(team, 2) { ReferenceId = "12", State = "Analysis in Progress" };
            var feature2 = new Feature(team, 2) { ReferenceId = "1337" };

            var features = new List<Feature>() { feature1, feature2 };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            featureRepositoryMock.Setup(x => x.FeatureWithReferenceId(It.IsAny<string>())).Returns((string referenceId) => features.SingleOrDefault(feature => feature.ReferenceId == referenceId));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(2));

                var feature = FeaturesHeldBy(project).Single(f => f.ReferenceId == "12");
                Assert.That(feature.IsUsingDefaultFeatureSize, Is.True);
                Assert.That(feature.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(7));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_NoRemainingWork_NoTotalWork_AddsDefaultRemainingWorkToFeature()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();
            project.DefaultAmountOfWorkItemsPerFeature = 12;


            var feature1 = new Feature(team, 0) { ReferenceId = "42" };
            var feature2 = new Feature(team, 2) { ReferenceId = "12" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(2));

                var feature = FeaturesHeldBy(project)[0];
                Assert.That(feature.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(12));
                Assert.That(feature.IsUsingDefaultFeatureSize, Is.True);
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_NoWorkForAnyFeature_SplitsAcrossAllAvailableTeams()
        {
            _ = CreateTeam();
            _ = CreateTeam();

            var portfolio = CreatePortfolio();
            portfolio.DefaultAmountOfWorkItemsPerFeature = 12;

            var feature1 = new Feature { ReferenceId = "42" };
            var feature2 = new Feature { ReferenceId = "12" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(portfolio), Has.Count.EqualTo(2));

                Assert.That(Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)), Has.Count.EqualTo(2));

                foreach (var feature in FeaturesHeldBy(portfolio))
                {
                    Assert.That(feature.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(12));
                    Assert.That(feature.IsUsingDefaultFeatureSize, Is.True);

                    Assert.That(Feature.LeafUnitIdsOf([feature]), Has.Count.EqualTo(2));
                }
            }
        }

        [Test]
        [TestCase(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 80, 8)]
        [TestCase(new[] { 2, 4, 10, 3, 4, 5, 9, 7, 8, 7 }, 80, 8)]
        [TestCase(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 120, 10)]
        [TestCase(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 0, 1)]
        [TestCase(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 1, 1)]
        [TestCase(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 65, 6)]
        [TestCase(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 85, 8)]
        public async Task UpdateFeaturesForProject_UseCalculatedDefault_AddsDefaultRemainingWorkBasedOnPercentileToFeature(int[] childItemCount, int percentile, int expectedValue)
        {
            var team = CreateTeam();
            var project = CreatePortfolio();

            project.UsePercentileToCalculateDefaultAmountOfWorkItems = true;
            project.PercentileHistoryInDays = 90;
            project.DefaultWorkItemPercentile = percentile;
            project.DefaultAmountOfWorkItemsPerFeature = 12;

            var feature1 = new Feature(team, 0) { ReferenceId = "42" };
            var feature2 = new Feature(team, 2) { ReferenceId = "12" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            var features = new List<Feature>();

            for (var index = 0; index < childItemCount.Length; index++)
            {
                var feature = new Feature
                {
                    Id = index
                };

                var remainingWork = childItemCount[index];
                feature.AddOrUpdateWorkForTeam(team, remainingWork, remainingWork);

                features.Add(feature);
            }

            projectMetricsServiceMock.Setup(x => x.GetCycleTimeDataForPortfolio(project, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(features);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var feature = FeaturesHeldBy(project)[0];
                Assert.That(feature.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(expectedValue));
                Assert.That(feature.IsUsingDefaultFeatureSize, Is.True);
            }
        }

        [Test]
        [TestCase(null)]
        [TestCase(0)]
        [TestCase(-5)]
        public async Task UpdateFeaturesForProject_UseCalculatedDefault_PercentileHistoryNotAPositiveLength_SamplesTheDefaultWindow(int? percentileHistoryInDays)
        {
            var team = CreateTeam();
            var project = CreatePortfolio();

            project.UsePercentileToCalculateDefaultAmountOfWorkItems = true;
            project.PercentileHistoryInDays = percentileHistoryInDays;

            var feature = new Feature(team, 0) { ReferenceId = "42" };
            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var sampledWindows = new List<TimeSpan>();
            projectMetricsServiceMock.Setup(x => x.GetCycleTimeDataForPortfolio(project, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Callback<Portfolio, DateTime, DateTime>((_, startDate, endDate) => sampledWindows.Add(endDate - startDate))
                .Returns(new List<Feature>());

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            Assert.That(sampledWindows, Has.Count.EqualTo(1));
            Assert.That(sampledWindows[0], Is.EqualTo(TimeSpan.FromDays(Portfolio.DefaultPercentileHistoryInDays)).Within(TimeSpan.FromSeconds(5)));
        }

        [Test]
        [TestCase(1, 2026, 3, 13)]
        [TestCase(30, 2026, 2, 12)]
        [TestCase(90, 2025, 12, 14)]
        public async Task UpdateFeaturesForProject_UseCalculatedDefault_SamplesTheHistoryEndingAtTheClockInstant(int historyInDays, int startYear, int startMonth, int startDay)
        {
            var theRefreshInstant = new DateTimeOffset(2026, 3, 14, 23, 30, 0, TimeSpan.Zero);
            var team = CreateTeam();
            var project = CreatePortfolio();

            project.UsePercentileToCalculateDefaultAmountOfWorkItems = true;
            project.PercentileHistoryInDays = historyInDays;

            var feature = new Feature(team, 0) { ReferenceId = "42" };
            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var sampledWindows = new List<(DateTime Start, DateTime End)>();
            projectMetricsServiceMock.Setup(x => x.GetCycleTimeDataForPortfolio(project, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Callback<Portfolio, DateTime, DateTime>((_, startDate, endDate) => sampledWindows.Add((startDate, endDate)))
                .Returns(new List<Feature>());

            await CreateSubject(new FakeLighthouseClock(theRefreshInstant)).UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            Assert.That(sampledWindows, Is.EqualTo(new[]
            {
                (new DateTime(startYear, startMonth, startDay, 23, 30, 0, DateTimeKind.Utc), new DateTime(2026, 3, 14, 23, 30, 0, DateTimeKind.Utc)),
            }));
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseCalculatedDefault_QueryHasNoMatches_AddsDefaultRemainingWork()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();

            project.UsePercentileToCalculateDefaultAmountOfWorkItems = true;
            project.PercentileHistoryInDays = 45;
            project.DefaultWorkItemPercentile = 80;
            project.DefaultAmountOfWorkItemsPerFeature = 12;


            var feature1 = new Feature(team, 0) { ReferenceId = "42" };
            var feature2 = new Feature(team, 2) { ReferenceId = "12" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));
            projectMetricsServiceMock.Setup(x => x.GetCycleTimeDataForPortfolio(project, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns(new List<Feature>());

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var feature = FeaturesHeldBy(project)[0];
                Assert.That(feature.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(12));
                Assert.That(feature.IsUsingDefaultFeatureSize, Is.True);
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_NoRemainingWork_NotTotalWork_SizeEstimateFieldSet_SizeEstimateNotAvailable_AddsDefaultRemainingWorkToFeature()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();
            project.DefaultAmountOfWorkItemsPerFeature = 12;
            project.OwnSizeEstimateField(1);


            var feature1 = new Feature(team, 0) { ReferenceId = "42", EstimatedSize = 0 };
            var feature2 = new Feature(team, 2) { ReferenceId = "12" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(2));
            Assert.That(FeaturesHeldBy(project)[0].FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(12));
        }

        [Test]
        public async Task UpdateFeaturesForProject_NoRemainingWork_NoTotalWork_SizeEstimateFieldSet_SizeEstimateAvailable_AddsEstimatedWorkToFeature()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();
            project.DefaultAmountOfWorkItemsPerFeature = 12;
            project.OwnSizeEstimateField(1);


            var feature1 = new Feature(team, 0) { ReferenceId = "42", EstimatedSize = 7 };
            var feature2 = new Feature(team, 2) { ReferenceId = "12" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(2));
            Assert.That(FeaturesHeldBy(project)[0].FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(7));
        }

        [Test]
        public async Task UpdateFeaturesForProject_NoRemainingWork_HasTotalWork_DoesNotAddDefaultRemainingWorkToFeature()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();
            project.DefaultAmountOfWorkItemsPerFeature = 12;


            var feature1 = new Feature(team, 0) { ReferenceId = "42" };
            var feature2 = new Feature(team, 2) { ReferenceId = "12" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            SetupWorkForFeature(feature1, 7, 0, team);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(2));
            Assert.That(FeaturesHeldBy(project)[0].FeatureWork.Sum(x => x.RemainingWorkItems), Is.Zero);
        }

        [Test]
        public async Task UpdateFeaturesForProject_NoTotalWork_MulitpleTeams_SplitsDefaultRemainingWorkByTeam()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();
            var project = CreatePortfolio();


            project.DefaultAmountOfWorkItemsPerFeature = 12;

            var feature1 = new Feature([(team1, 0, 12), (team2, 0, 10)]) { ReferenceId = "17" };
            var feature2 = new Feature([(team1, 2, 13), (team2, 2, 3)]) { ReferenceId = "19" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));
            SetupWorkForFeature(feature1, 0, 0);
            SetupWorkForFeature(feature2, 12, 12);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(2));

                var featureWork = FeaturesHeldBy(project)[0].FeatureWork;
                Assert.That(featureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(12));
                Assert.That(featureWork[^1].RemainingWorkItems, Is.EqualTo(6));
                Assert.That(featureWork[^1].RemainingWorkItems, Is.EqualTo(6));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_SingleTeamInvolved_FindsRemainingWorkByTeam()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();


            var remainingWorkItems = 12;
            var feature = new Feature(team, remainingWorkItems) { ReferenceId = "42" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));
            SetupWorkForFeature(feature, 12, remainingWorkItems, team);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            var actualFeature = FeaturesHeldBy(project).Single();
            Assert.That(actualFeature.GetRemainingWorkForTeam(team), Is.EqualTo(remainingWorkItems));
        }


        [Test]
        public async Task UpdateFeaturesForProject_MultipleTeamsInvolved()
        {
            _ = CreateTeam();
            _ = CreateTeam();
            var project = CreatePortfolio();


            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>())).Returns(Task.FromResult(new List<Feature>()));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            workTrackingConnectorMock.As<IFeatureSource>().Verify(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None), Times.Exactly(1));
        }

        [Test]
        public async Task UpdateFeaturesForProject_TwoTeamsInvolved_IndividualFeatures_FindsRemainingWorkByTeam()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();

            var project = CreatePortfolio();

            var remainingWorkItemsFeature1 = 12;
            var remainingWorkItemsFeature2 = 7;
            var feature1 = new Feature(team1, remainingWorkItemsFeature1) { ReferenceId = "1" };
            var feature2 = new Feature(team2, remainingWorkItemsFeature1) { ReferenceId = "2" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature1, feature2 }));

            SetupWorkForFeature(feature1, 12, remainingWorkItemsFeature1, team1);
            SetupWorkForFeature(feature2, 12, remainingWorkItemsFeature2, team2);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            var actualFeature1 = FeaturesHeldBy(project)[0];
            Assert.That(actualFeature1.GetRemainingWorkForTeam(team1), Is.EqualTo(remainingWorkItemsFeature1));
            var actualFeature2 = FeaturesHeldBy(project)[^1];
            Assert.That(actualFeature2.GetRemainingWorkForTeam(team2), Is.EqualTo(remainingWorkItemsFeature2));
        }

        [Test]
        public async Task UpdateFeaturesForProject_TwoTeamsInvolved_SingleFeature_FindsRemainingWorkByTeam()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();

            var project = CreatePortfolio();

            var remainingWorkItemsTeam1 = 12;
            var remainingWorkItemsTeam2 = 7;
            var feature = new Feature(team1, remainingWorkItemsTeam1) { ReferenceId = "1" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            SetupWorkForFeature(feature, 12, remainingWorkItemsTeam1, team1);
            SetupWorkForFeature(feature, 12, remainingWorkItemsTeam2, team2);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            var actualFeature = FeaturesHeldBy(project).Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(actualFeature.GetRemainingWorkForTeam(team1), Is.EqualTo(remainingWorkItemsTeam1));
                Assert.That(actualFeature.GetRemainingWorkForTeam(team2), Is.EqualTo(remainingWorkItemsTeam2));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_NoOwningTeam_SplitsWorkByAllInvolvedTeams()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();

            var project = CreatePortfolio();
            project.DefaultAmountOfWorkItemsPerFeature = 12;

            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0) };
            var feature = new Feature(testTeams) { ReferenceId = "42" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));
            SetupWorkForFeature(feature, 0, 0);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(project).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(2));
                Assert.That(featureToVerify.FeatureWork[0].TotalWorkItems, Is.EqualTo(6));
                Assert.That(featureToVerify.FeatureWork[^1].TotalWorkItems, Is.EqualTo(6));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_OwningTeam_AssignsAllWorkToOwningTeam()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();

            var project = CreatePortfolio();
            project.DefaultAmountOfWorkItemsPerFeature = 12;
            project.OwningTeam = team2;


            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0) };
            var feature = new Feature(testTeams) { ReferenceId = "42" };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));
            SetupWorkForFeature(feature, 0, 0);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(project).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(1));
                Assert.That(featureToVerify.FeatureWork[^1].TotalWorkItems, Is.EqualTo(12));
                Assert.That(featureToVerify.FeatureWork[^1].TeamId, Is.EqualTo(team2.Id));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_NoOwningTeam_FeatureOwnerDefined_AssignsAllWorkToOwningTeam()
        {
            var team1 = CreateTeam();
            team1.Name = "Godzilla";

            var team2 = CreateTeam();
            team2.Name = "The Most Awesome";

            var portfolio = CreatePortfolio();
            portfolio.DefaultAmountOfWorkItemsPerFeature = 12;
            portfolio.OwningTeam = null;
            portfolio.OwnFeatureOwnerField(1);

            AddAdditionalField(portfolio, 1, "MyCustomField", "My Custom Field");

            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0) };
            var feature = new Feature(testTeams)
            {
                ReferenceId = "42",
                AdditionalFieldValues =
                {
                    [1] = @"Project\The Most Awesome\Features"
                }
            };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));
            SetupWorkForFeature(feature, 0, 0);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(portfolio).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(1));
                Assert.That(featureToVerify.FeatureWork[^1].TotalWorkItems, Is.EqualTo(12));
                Assert.That(featureToVerify.FeatureWork[^1].TeamId, Is.EqualTo(team2.Id));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_OwningTeam_FeatureOwnerDefined_AssignsAllWorkToFeatureOwningTeam()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();
            team2.Name = "The Most Awesome";

            var portfolio = CreatePortfolio();
            portfolio.DefaultAmountOfWorkItemsPerFeature = 12;
            portfolio.OwningTeam = team1;
            portfolio.OwnFeatureOwnerField(12);

            AddAdditionalField(portfolio, 12, "MyCustomField", "My Custom Field");

            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0) };
            var feature = new Feature(testTeams)
            {
                ReferenceId = "42",
                AdditionalFieldValues =
                {
                    [12] = @"Project\The Most Awesome\Features"
                }
            };

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));
            SetupWorkForFeature(feature, 0, 0);

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(portfolio).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(1));
                Assert.That(featureToVerify.FeatureWork[^1].TotalWorkItems, Is.EqualTo(12));
                Assert.That(featureToVerify.FeatureWork[^1].TeamId, Is.EqualTo(team2.Id));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_NoOwningTeam_MultipleFeatureOwnerDefined_SplitsAllWorkAcrossFeatureOwningTeams()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();
            team2.Name = "The Most Awesome";

            var team3 = CreateTeam();
            team3.Name = "Other";

            var portfolio = CreatePortfolio();
            portfolio.DefaultAmountOfWorkItemsPerFeature = 12;
            portfolio.OwnFeatureOwnerField(1);

            AddAdditionalField(portfolio, 1, "MyCustomField", "My Custom Field");

            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0), (team3, 0, 0) };
            var feature = new Feature(testTeams)
            {
                ReferenceId = "42",
                AdditionalFieldValues =
                {
                    [1] = "The Most Awesome;Other"
                }
            };
            SetupWorkForFeature(feature, 0, 0);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(portfolio).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(2));
                Assert.That(featureToVerify.FeatureWork[0].TotalWorkItems, Is.EqualTo(6));
                Assert.That(featureToVerify.FeatureWork[0].TeamId, Is.EqualTo(team2.Id));
                Assert.That(featureToVerify.FeatureWork[1].TotalWorkItems, Is.EqualTo(6));
                Assert.That(featureToVerify.FeatureWork[1].TeamId, Is.EqualTo(team3.Id));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_OwningTeam_MultipleFeatureOwnerDefined_SplitsAllWorkAcrossFeatureOwningTeams()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();
            team2.Name = "The Most Awesome";

            var team3 = CreateTeam();
            team3.Name = "Other";

            var portfolio = CreatePortfolio();
            portfolio.DefaultAmountOfWorkItemsPerFeature = 12;
            portfolio.OwnFeatureOwnerField(1);
            portfolio.OwningTeam = team1;

            AddAdditionalField(portfolio, 1, "MyCustomField", "My Custom Field");

            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0), (team3, 0, 0) };
            var feature = new Feature(testTeams)
            {
                ReferenceId = "42",
                AdditionalFieldValues =
                {
                    [1] = "The Most Awesome;Other"
                }
            };
            SetupWorkForFeature(feature, 0, 0);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(portfolio).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(2));
                Assert.That(featureToVerify.FeatureWork[0].TotalWorkItems, Is.EqualTo(6));
                Assert.That(featureToVerify.FeatureWork[0].TeamId, Is.EqualTo(team2.Id));
                Assert.That(featureToVerify.FeatureWork[1].TotalWorkItems, Is.EqualTo(6));
                Assert.That(featureToVerify.FeatureWork[1].TeamId, Is.EqualTo(team3.Id));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_OwningTeam_FeatureOwnerNotFound_AssignsWorkToOwningTeam()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();
            team2.Name = "The Most Awesome";

            var team3 = CreateTeam();
            team3.Name = "Other";

            var portfolio = CreatePortfolio();
            portfolio.DefaultAmountOfWorkItemsPerFeature = 12;
            portfolio.OwnFeatureOwnerField(1);
            portfolio.OwningTeam = team1;

            AddAdditionalField(portfolio, 1, "MyCustomField", "My Custom Field");

            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0), (team3, 0, 0) };
            var feature = new Feature(testTeams)
            {
                ReferenceId = "42",
                AdditionalFieldValues =
                {
                    [1] = "Some Random String That does not contain a team name!"
                }
            };
            SetupWorkForFeature(feature, 0, 0);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(portfolio).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(1));
                Assert.That(featureToVerify.FeatureWork[0].TotalWorkItems, Is.EqualTo(12));
                Assert.That(featureToVerify.FeatureWork[0].TeamId, Is.EqualTo(team1.Id));
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_UseDefaultWork_NoOwningTeam_FeatureOwnerNotFound_SplitsAcrossAllTeams()
        {
            var team1 = CreateTeam();
            var team2 = CreateTeam();
            team2.Name = "The Most Awesome";

            var team3 = CreateTeam();
            team3.Name = "Other";

            var portfolio = CreatePortfolio();
            portfolio.DefaultAmountOfWorkItemsPerFeature = 15;
            portfolio.OwnFeatureOwnerField(1);

            AddAdditionalField(portfolio, 1, "MyCustomField", "My Custom Field");

            var testTeams = new List<(Team team, int remainingItems, int totalItems)> { (team1, 0, 0), (team2, 0, 0), (team3, 0, 0) };
            var feature = new Feature(testTeams)
            {
                ReferenceId = "42",
                AdditionalFieldValues =
                {
                    [1] = "Some Random String That does not contain a team name!"
                }
            };
            SetupWorkForFeature(feature, 0, 0);

            workTrackingConnectorMock.As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(portfolio.OnItsConnection(), CancellationToken.None)).Returns(Task.FromResult(new List<Feature> { feature }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(portfolio).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                var featureToVerify = FeaturesHeldBy(portfolio).Single();

                Assert.That(featureToVerify.FeatureWork, Has.Count.EqualTo(3));

                foreach (var fw in featureToVerify.FeatureWork)
                {
                    Assert.That(fw.TotalWorkItems, Is.EqualTo(5));
                }
            }
        }

        [Test]
        public async Task UpdateFeaturesForProject_HasRemainingWork_InStateToOverrideRealWork_ActualWorkExceedsDefault_UsesActualWork()
        {
            var team = CreateTeam();
            var project = CreatePortfolio();

            project.DefaultAmountOfWorkItemsPerFeature = 7;
            project.OverrideRealChildCountStates.Add("Analysis in Progress");

            // Feature has 11 child stories (total) - default is only 7
            // Since 11 > 7, we expect 11 to be used, not 7
            var feature = new Feature(team, 11) { ReferenceId = "12", State = "Analysis in Progress" };
            SetupWorkForFeature(feature, 11, 11, team);

            workTrackingConnectorMock
                .As<IFeatureSource>().Setup(x => x.GetFeaturesForPortfolio(project.OnItsConnection(), CancellationToken.None))
                .Returns(Task.FromResult(new List<Feature> { feature }));

            var subject = CreateSubject();
            await subject.UpdateFeaturesForPortfolio(Known(project).OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FeaturesHeldBy(project), Has.Count.EqualTo(1));

                var actualFeature = FeaturesHeldBy(project).Single();
                Assert.That(actualFeature.IsUsingDefaultFeatureSize, Is.False);
                Assert.That(actualFeature.FeatureWork.Sum(x => x.RemainingWorkItems), Is.EqualTo(11));
            }
        }

        private static void AddAdditionalField(Portfolio portfolio, int id, string reference,
            string displayName)
        {
            portfolio.StoredOn.AdditionalFieldDefinitions.Add(
                new AdditionalFieldDefinition
                {
                    DisplayName = displayName,
                    Reference = reference,
                    Id = id,
                });
        }

        private PortfolioFeatureRefresh CreateSubject()
        {
            return CreateSubject(new FakeLighthouseClock(DateTimeOffset.UtcNow));
        }

        private PortfolioFeatureRefresh CreateSubject(ILighthouseClock clock)
        {
            return TheRefreshBuilder(clock).BuildPortfolioRefresh();
        }
    }
}
