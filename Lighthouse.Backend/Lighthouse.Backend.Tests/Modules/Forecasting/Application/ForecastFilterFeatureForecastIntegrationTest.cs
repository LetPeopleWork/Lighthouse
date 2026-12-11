using Lighthouse.Backend.Tests.TestDoubles;
using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application
{
    [TestFixture]
    public class ForecastFilterFeatureForecastIntegrationTest
    {
        private const string BugExclusionWarning = "Filter excluded all throughput; showing unfiltered forecast";

        private static readonly string[] UserStoriesOnly = ["US-1", "US-2"];
        private static readonly string[] BugExcludedTeamFiltered = ["US-T1"];
        private static readonly string[] BugIncludedTeamUnfiltered = ["BUG-T2", "US-T2"];
        private static readonly string[] BugsOnlyFallback = ["BUG-1", "BUG-2"];

        private Mock<IWorkItemRepository> workItemRepositoryMock;
        private Mock<IFeatureRepository> featureRepositoryMock;
        private Mock<IForecastService> forecastServiceMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<ILicenseService> licenseServiceMock;
        private List<WorkItem> workItems;
        private readonly Dictionary<int, Team> teams = [];
        private TeamMetricsService subject;
        private ForecastThroughput forecastThroughput;

        [SetUp]
        public void Setup()
        {
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            featureRepositoryMock = new Mock<IFeatureRepository>();
            forecastServiceMock = new Mock<IForecastService>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            blackoutPeriodServiceMock.Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>())).Returns([]);

            licenseServiceMock = new Mock<ILicenseService>();
            licenseServiceMock.Setup(s => s.CanUsePremiumFeatures()).Returns(true);

            var appSettingsServiceMock = new Mock<IAppSettingService>();
            appSettingsServiceMock.Setup(x => x.GetTeamDataRefreshSettings())
                .Returns(new RefreshSettings { Interval = 1 });

            var forecastFilterRuleService = new ForecastFilterRuleService(
                new RuleEvaluator<WorkItem>(),
                new WorkItemFieldProvider(),
                licenseServiceMock.Object,
                Lighthouse.Backend.Tests.TestDoubles.LeafCapacityFromTheTeam.OfNoTeam);

            var serviceProvider = new Mock<IServiceProvider>();
            serviceProvider.Setup(sp => sp.GetService(typeof(Lighthouse.Backend.Cache.Cache<string, object>)))
                .Returns(new Lighthouse.Backend.Cache.Cache<string, object>());
            serviceProvider.Setup(sp => sp.GetService(typeof(IForecastService)))
                .Returns(forecastServiceMock.Object);
            serviceProvider.Setup(sp => sp.GetService(typeof(IHowManyForecaster)))
                .Returns(new ForecastingAnswersToFlowMetrics(serviceProvider.Object, LeafCapacityFromTheTeam.OfNoTeam));

            workItems = new List<WorkItem>();
            workItemRepositoryMock.AnswersTeamReadsFrom(workItems);

            subject = new TeamMetricsService(
                Mock.Of<ILogger<TeamMetricsService>>(),
                workItemRepositoryMock.Object,
                featureRepositoryMock.Object,
                appSettingsServiceMock.Object,
                serviceProvider.Object,
                blackoutPeriodServiceMock.Object,
                forecastFilterRuleService,
                new ForecastWindowFromTheTeam(),
                Mock.Of<IWorkItemStateTransitionRepository>(),
                TestToday.Clock);

            teams.Clear();
            forecastThroughput = new ForecastThroughput(subject, forecastFilterRuleService, LeafCapacityFromTheTeam.OfTheTeams(teams), TestToday.Clock);
        }

        [TearDown]
        public void TearDown()
        {
            subject.InvalidateTeamMetrics(BuildTeam(teamId: 9001));
            subject.InvalidateTeamMetrics(BuildTeam(teamId: 9002));
        }

        [Test]
        public void FeatureForecast_TeamWithBugExclusionRule_DrawsThroughputFromNonBugClosesOnly()
        {
            var team = BuildTeamWithBugExclusion(teamId: 9001);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-1", daysAgo: 5);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-2", daysAgo: 7);

            var status = TheStatusOf(team);

            var closedItems = status.Throughput.ItemsPerDay.SelectMany(items => items).ToList();
            Assert.That(closedItems.Select(i => i.ReferenceId), Does.Not.Contain("BUG-1"));
            Assert.That(closedItems.Select(i => i.ReferenceId), Is.EquivalentTo(UserStoriesOnly));
        }

        [Test]
        public void FeatureForecast_ResponseAfterFilterApplied_IncludesFilterAppliedTrueAndExcludedSummary()
        {
            var team = BuildTeamWithBugExclusion(teamId: 9001);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-1", daysAgo: 5);

            var status = TheStatusOf(team);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.FilterApplied, Is.True);
                Assert.That(status.ExcludedSummary, Is.Not.Null.And.Not.Empty);
            }
        }

        [Test]
        public void FeatureForecast_TeamWithoutRuleSet_ReturnsFilterAppliedFalseAndIdenticalDatesToToday()
        {
            var team = BuildTeam(teamId: 9001);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-1", daysAgo: 5);

            var withSetting = TheStatusOf(team);
            var skip = TheStatusOf(team, ThroughputFilterMode.SkipFilter);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(withSetting.FilterApplied, Is.False);
                Assert.That(withSetting.ExcludedSummary, Is.Null);
                Assert.That(withSetting.Throughput.Total, Is.EqualTo(skip.Throughput.Total));
                Assert.That(withSetting.Throughput.History, Is.EqualTo(skip.Throughput.History));
            }
        }

        [Test]
        public void FeatureForecast_MultiTeamFeature_AppliesEachTeamsFilterIndependently()
        {
            var teamWithFilter = BuildTeamWithBugExclusion(teamId: 9001);
            var teamWithoutFilter = BuildTeam(teamId: 9002);

            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-T1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-T1", daysAgo: 5);
            AddClosedWorkItem(teamId: 9002, type: "Bug", referenceId: "BUG-T2", daysAgo: 3);
            AddClosedWorkItem(teamId: 9002, type: "User Story", referenceId: "US-T2", daysAgo: 5);

            var statusFiltered = TheStatusOf(teamWithFilter);
            var statusUnfiltered = TheStatusOf(teamWithoutFilter);

            var filteredRefs = statusFiltered.Throughput.ItemsPerDay.SelectMany(items => items).Select(i => i.ReferenceId).ToList();
            var unfilteredRefs = statusUnfiltered.Throughput.ItemsPerDay.SelectMany(items => items).Select(i => i.ReferenceId).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(statusFiltered.FilterApplied, Is.True);
                Assert.That(filteredRefs, Is.EquivalentTo(BugExcludedTeamFiltered));
                Assert.That(statusUnfiltered.FilterApplied, Is.False);
                Assert.That(unfilteredRefs, Is.EquivalentTo(BugIncludedTeamUnfiltered));
            }
        }

        [Test]
        public void FeatureForecast_RuleSetExcludesAllThroughput_FallsBackToUnfilteredWithLockedWarningSummary()
        {
            var team = BuildTeamWithBugExclusion(teamId: 9001);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-2", daysAgo: 5);

            var status = TheStatusOf(team);

            var refs = status.Throughput.ItemsPerDay.SelectMany(items => items).Select(i => i.ReferenceId).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(status.FilterApplied, Is.False);
                Assert.That(status.ExcludedSummary, Is.EqualTo(BugExclusionWarning));
                Assert.That(refs, Is.EquivalentTo(BugsOnlyFallback));
            }
        }

        [Test]
        public void FeatureForecast_RequestDoesNotCarryApplyFilterOverride_StillRespectsTeamSettingViaDefaultMode()
        {
            var team = BuildTeamWithBugExclusion(teamId: 9001);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-1", daysAgo: 5);

            var defaultMode = TheStatusOf(team);
            var explicitApply = TheStatusOf(team, ThroughputFilterMode.ApplyFilter);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(defaultMode.FilterApplied, Is.True);
                Assert.That(defaultMode.Throughput.Total, Is.EqualTo(explicitApply.Throughput.Total));
            }
        }

        [Test]
        public void FeatureForecast_CacheKey_FilteredAndUnfilteredSeriesCacheIndependently()
        {
            var team = BuildTeamWithBugExclusion(teamId: 9001);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-1", daysAgo: 5);

            var filtered = TheStatusOf(team, ThroughputFilterMode.ApplyFilter);
            var unfiltered = TheStatusOf(team, ThroughputFilterMode.SkipFilter);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filtered.Throughput.Total, Is.EqualTo(1));
                Assert.That(unfiltered.Throughput.Total, Is.EqualTo(2));
            }
        }

        [Test]
        public void FeatureForecast_IdenticalTeamStateAndRuleSet_ProducesIdenticalThroughputAndChipData()
        {
            var teamFirstRun = BuildTeamWithBugExclusion(teamId: 9001);
            AddClosedWorkItem(teamId: 9001, type: "Bug", referenceId: "BUG-1", daysAgo: 3);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-1", daysAgo: 5);
            AddClosedWorkItem(teamId: 9001, type: "User Story", referenceId: "US-2", daysAgo: 7);

            var firstRun = TheStatusOf(teamFirstRun);

            subject.InvalidateTeamMetrics(teamFirstRun);
            var teamSecondRun = BuildTeamWithBugExclusion(teamId: 9001);
            var secondRun = TheStatusOf(teamSecondRun);

            var firstRefs = firstRun.Throughput.ItemsPerDay.SelectMany(items => items).Select(i => i.ReferenceId).OrderBy(r => r).ToList();
            var secondRefs = secondRun.Throughput.ItemsPerDay.SelectMany(items => items).Select(i => i.ReferenceId).OrderBy(r => r).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(secondRun.FilterApplied, Is.EqualTo(firstRun.FilterApplied));
                Assert.That(secondRun.ExcludedSummary, Is.EqualTo(firstRun.ExcludedSummary));
                Assert.That(secondRun.Throughput.Total, Is.EqualTo(firstRun.Throughput.Total));
                Assert.That(secondRun.Throughput.History, Is.EqualTo(firstRun.Throughput.History));
                Assert.That(secondRefs, Is.EqualTo(firstRefs));
            }
        }

        private ForecastThroughputStatus TheStatusOf(Team team, ThroughputFilterMode mode = ThroughputFilterMode.RespectTeamSetting)
        {
            teams[team.Id] = team;

            return forecastThroughput.StatusOf(team, mode);
        }

        private static Team BuildTeam(int teamId)
        {
            return new Team
            {
                Id = teamId,
                Name = $"Team-{teamId}",
                ThroughputHistory = 30,
                StoredOn = new WorkTrackingSystemConnection { Name = $"Conn-{teamId}" },
            };
        }

        private static Team BuildTeamWithBugExclusion(int teamId)
        {
            var team = BuildTeam(teamId);
            var ruleSet = new WorkItemRuleSet
            {
                Conditions =
                [
                    new WorkItemRuleCondition { FieldKey = "workitem.type", Operator = "equals", Value = "Bug" }
                ]
            };
            team.ForecastFilterRuleSetJson = JsonSerializer.Serialize(ruleSet);
            return team;
        }

        private WorkItem AddClosedWorkItem(int teamId, string type, string referenceId, int daysAgo)
        {
            var workItem = new WorkItem
            {
                Id = workItems.Count + 1,
                StateCategory = StateCategories.Done,
                TeamId = teamId,
                ParentReferenceId = string.Empty,
                ReferenceId = referenceId,
                Name = referenceId,
                Type = type,
                StartedDate = TestToday.AmbientAsUtcMidnight.AddDays(-(daysAgo + 5)),
                ClosedDate = TestToday.AmbientAsUtcMidnight.AddDays(-daysAgo),
            };
            workItems.Add(workItem);
            return workItem;
        }
    }
}
