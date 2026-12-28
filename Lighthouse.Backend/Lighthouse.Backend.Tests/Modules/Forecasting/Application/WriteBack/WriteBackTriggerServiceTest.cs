using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application.WriteBack
{
    public partial class WriteBackTriggerServiceTest
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Contains(portfolio))];

        private readonly ForecastsOfTheFeaturesItIsShown forecastsTheReaderIsShown = new();

        private Task<IReadOnlyList<WriteBackFieldUpdate>> ForecastWriteBackOf(WriteBackTriggerService service, Portfolio portfolio)
        {
            forecastsTheReaderIsShown.Show(FeaturesHeldBy(portfolio));
            return service.ResolveForecastWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));
        }

        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IWorkItemRepository> workItemRepositoryMock;
        private Mock<IBlackoutPeriodService> blackoutPeriodServiceMock;
        private Mock<ILogger<WriteBackTriggerService>> loggerMock;
        private Mock<ISleRisk> sleRiskMock;

        // Bug #5567 root cause D - the subject's clock, the seeded work items and the expected
        // dates all hang off one fixed instant, so an expectation can no longer agree with the
        // subject just because both read the wall clock.
        private static readonly DateTimeOffset FixedInstant = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

        private static readonly DateTime FixedNowUtc = new(2026, 3, 10, 9, 0, 0, DateTimeKind.Utc);

        [SetUp]
        public void Setup()
        {
            arrangedFeatures.Clear();
            licenseServiceMock = new Mock<ILicenseService>();
            workItemRepositoryMock = new Mock<IWorkItemRepository>();
            blackoutPeriodServiceMock = new Mock<IBlackoutPeriodService>();
            loggerMock = new Mock<ILogger<WriteBackTriggerService>>();
            sleRiskMock = new Mock<ISleRisk>();

            sleRiskMock
                .Setup(s => s.Of(It.IsAny<Team>()))
                .Returns([]);

            licenseServiceMock.Setup(l => l.CanUsePremiumFeatures()).Returns(true);
            blackoutPeriodServiceMock
                .Setup(s => s.GetEffectiveBlackoutDays(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                .Returns([]);
        }

        [Test]
        public void ResolveWriteBackForTeam_NoMappings_ResolvesNothing()
        {
            var team = CreateTeamWithWorkItems();

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public void ResolveWriteBackForTeam_NoTeamLevelMappings_ResolvesNothing()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public void ResolveWriteBackForTeam_NotPremiumLicense_ResolvesNothing()
        {
            licenseServiceMock.Setup(l => l.CanUsePremiumFeatures()).Returns(false);

            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            // Seeded on purpose: without an item the plan is empty whether the licence gate fires or
            // not, and the assertion below would hold for a build that had no gate at all.
            SetupWorkItemsForTeam(team.Id, [CreateWorkItem("101", StateCategories.Doing, team, startedDate: FixedNowUtc.AddDays(-5))]);

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public void ResolveWriteBackForTeam_WorkItemAgeCycleTime_WritesAgeForDoingItems()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var doingItem = CreateWorkItem("101", StateCategories.Doing, team, startedDate: FixedNowUtc.AddDays(-5));
            var todoItem = CreateWorkItem("102", StateCategories.ToDo, team);

            SetupWorkItemsForTeam(team.Id, [doingItem, todoItem]);

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].WorkItemId == "101" &&
                        updates[0].TargetFieldReference == "Custom.Age" &&
                        updates[0].Value == "6");
        }

        [Test]
        public void ResolveWriteBackForTeam_WorkItemAgeCycleTime_StaysTodayAnchoredAfterTheAsOfDateFix()
        {
            // Story 5508 CI5: slice 03 makes every Work-Item-Age *dashboard* surface a function of the
            // selected date. Write-back must NOT follow — it keeps emitting the age as of today.
            // Deliberately NOT expressed as `doingItem.WorkItemAge(TestToday.Zone, TestToday.Ambient).ToString()`: that expectation would
            // move with the property and therefore pin nothing. The literal is the point.
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var doingItem = CreateWorkItem("101", StateCategories.Doing, team, startedDate: FixedNowUtc.AddDays(-5));

            SetupWorkItemsForTeam(team.Id, [doingItem]);

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].Value == "6");
        }

        [Test]
        public void ResolveWriteBackForTeam_WorKItemAgeCycleTime_WritesCycleTimeForDoneItems()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.CycleTime"));

            var toDo = CreateWorkItem("201", StateCategories.ToDo, team, startedDate: FixedNowUtc.AddDays(-3));
            var doneItem = CreateWorkItem("202", StateCategories.Done, team, startedDate: FixedNowUtc.AddDays(-7), closedDate: FixedNowUtc);

            SetupWorkItemsForTeam(team.Id, [toDo, doneItem]);

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].WorkItemId == "202" &&
                        updates[0].TargetFieldReference == "Custom.CycleTime" &&
                        updates[0].Value == doneItem.CycleTime(TestToday.Zone).ToString());
        }

        [Test]
        public void ResolveWriteBackForTeam_NoMatchingWorkItems_ResolvesNothing()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var todoItem = CreateWorkItem("401", StateCategories.ToDo, team);
            SetupWorkItemsForTeam(team.Id, [todoItem]);

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public void ResolveWriteBackForTeam_ExceptionOccurs_DoesNotThrow()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var doingItem = CreateWorkItem("501", StateCategories.Doing, team, startedDate: FixedNowUtc.AddDays(-3));
            SetupWorkItemsForTeam(team.Id, [doingItem]);

            // Resolution no longer performs I/O of its own, so the failure has to come from something it
            // still reads. The promise is unchanged: a broken read must not take the refresh down with it.
            workItemRepositoryMock
                .Setup(r => r.ItemsOfTeam(It.IsAny<int>()))
                .Throws(new InvalidOperationException("Repository unavailable"));

            var subject = CreateSubject();

            Assert.DoesNotThrow(() => subject.ResolveWriteBackForTeam(team, team.StoredOn));
        }

        [Test]
        public void ResolveWriteBackForTeam_ExceptionOccurs_LogsError()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var doingItem = CreateWorkItem("601", StateCategories.Doing, team, startedDate: FixedNowUtc.AddDays(-3));
            SetupWorkItemsForTeam(team.Id, [doingItem]);

            // Resolution no longer performs I/O of its own, so the failure has to come from something it
            // still reads. The promise is unchanged: a broken read must not take the refresh down with it.
            workItemRepositoryMock
                .Setup(r => r.ItemsOfTeam(It.IsAny<int>()))
                .Throws(new InvalidOperationException("Repository unavailable"));

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            AssertSingleErrorLoggedContaining("Write-back resolution failed for team");
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_NoMappings_ResolvesNothing()
        {
            var portfolio = CreatePortfolioWithFeatures();

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_NoMappings_ResolvesNothing()
        {
            var portfolio = CreatePortfolioWithFeatures();

            var subject = CreateSubject();

            var plan = await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_NoPortfolioLevelMappings_ResolvesNothing()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var subject = CreateSubject();

            var plan = await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_NotPremiumLicense_ResolvesNothing()
        {
            licenseServiceMock.Setup(l => l.CanUsePremiumFeatures()).Returns(false);

            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));

            // See the team case: an empty Portfolio makes this assertion true for the wrong reason.
            Hold(portfolio, CreateFeature("F-1", StateCategories.Doing, new Team { Id = 1, Name = "Team 1" }, remainingItems: 5, totalItems: 10));

            var subject = CreateSubject();

            var plan = await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_NotPremiumLicense_ResolvesNothing()
        {
            licenseServiceMock.Setup(l => l.CanUsePremiumFeatures()).Returns(false);

            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85", WriteBackTargetValueType.Date));

            // See the team case: an empty Portfolio makes this assertion true for the wrong reason.
            Hold(portfolio, CreateFeatureWithForecast("F-1", StateCategories.Doing, new Team { Id = 1, Name = "Team 1" }, daysAt85: 20));

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_FeatureSize_WritesAllFeatures()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));

            var team = new Team { Id = 1, Name = "Team 1" };
            var feature1 = CreateFeature("F-1", StateCategories.Doing, team, remainingItems: 5, totalItems: 10);
            var feature2 = CreateFeature("F-2", StateCategories.ToDo, team, remainingItems: 8, totalItems: 8);
            Hold(portfolio, feature1);
            Hold(portfolio, feature2);

            var subject = CreateSubject();

            var plan = await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            AssertPlanned(plan, updates =>
                        updates.Count == 2 &&
                        updates.Any(u => u.WorkItemId == "F-1" && u.Value == "10") &&
                        updates.Any(u => u.WorkItemId == "F-2" && u.Value == "8"));
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_ForecastPercentile_WritesDateForOpenFeatures()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85", WriteBackTargetValueType.Date));

            var team = new Team { Id = 1, Name = "Team 1" };
            var openFeature = CreateFeatureWithForecast("F-10", StateCategories.Doing, team, daysAt85: 14);
            var doneFeature = CreateFeatureWithForecast("F-11", StateCategories.Done, team, daysAt85: 5);
            Hold(portfolio, openFeature);
            Hold(portfolio, doneFeature);

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            const string expectedDate = "2026-03-24";

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].WorkItemId == "F-10" &&
                        updates[0].TargetFieldReference == "Custom.Forecast85" &&
                        updates[0].Value == expectedDate);
        }

        // Every percentile of the arranged forecast falls on a day of its own, so reading the wrong one writes another date.
        [TestCase(WriteBackValueSource.ForecastPercentile70, "2026-03-30")]
        [TestCase(WriteBackValueSource.ForecastPercentile95, "2026-04-19")]
        [TestCase(WriteBackValueSource.ForecastedStartPercentile70, "2026-03-30")]
        [TestCase(WriteBackValueSource.ForecastedStartPercentile95, "2026-04-19")]
        public async Task ResolveForecastWriteBackForPortfolio_PercentileSource_WritesTheDayOfThatPercentile(WriteBackValueSource source, string expectedDate)
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(CreateMapping(source, WriteBackAppliesTo.Portfolio, "Custom.Date"));

            var feature = CreateFeatureWithForecast("F-25", StateCategories.ToDo, new Team { Id = 1, Name = "Team 1" });
            var days = new Dictionary<int, int> { { 10, 50 }, { 20, 20 }, { 30, 15 }, { 40, 15 } };
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceCompletion([new WhenForecast(days) { TeamId = 1, NumberOfItems = 5, HasSufficientData = true }]);
            ForecastsArrangedForTheFeatures.Of(feature).ReplaceStarts([new StartForecast(days, FixedNowUtc)]);
            Hold(portfolio, feature);

            var plan = await ForecastWriteBackOf(CreateSubject(), portfolio);

            AssertPlanned(plan, updates => updates.Count == 1 && updates[0].Value == expectedDate);
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_ForecastAsFormattedText_UsesDateFormat()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile50, WriteBackAppliesTo.Portfolio, "Custom.Forecast50", WriteBackTargetValueType.FormattedText, "MM/dd/yyyy"));

            var team = new Team { Id = 1, Name = "Team 1" };
            var feature = CreateFeatureWithForecast("F-20", StateCategories.Doing, team, daysAt50: 10);
            Hold(portfolio, feature);

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            const string expectedDate = "03/20/2026";

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].Value == expectedDate);
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_ForecastNotAvailable_SkipsFeature()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85", WriteBackTargetValueType.Date));

            var team = new Team { Id = 1, Name = "Team 1" };
            var featureNoForecast = CreateFeature("F-30", StateCategories.Doing, team, remainingItems: 5, totalItems: 10);
            Hold(portfolio, featureNoForecast);

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_ExceptionOccurs_DoesNotThrow()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));

            var team = new Team { Id = 1, Name = "Team 1" };
            var feature = CreateFeature("F-40", StateCategories.Doing, team, remainingItems: 3, totalItems: 7);
            Hold(portfolio, feature);

            // Resolution no longer performs I/O of its own, so the failure has to come from something it
            // still reads. The promise is unchanged: a broken read must not take the refresh down with it.
            licenseServiceMock.Setup(l => l.CanUsePremiumFeatures()).Throws(new InvalidOperationException("Licence check unavailable"));

            var subject = CreateSubject();

            await Assert.DoesNotThrowAsync(() => subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio)));
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_OnlyWritesNonForecastMappings()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85", WriteBackTargetValueType.Date));

            var team = new Team { Id = 1, Name = "Team 1" };
            var feature = CreateFeatureWithForecast("F-50", StateCategories.Doing, team, remainingItems: 4, totalItems: 12, daysAt85: 20);
            Hold(portfolio, feature);

            var subject = CreateSubject();

            var plan = await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].TargetFieldReference == "Custom.Size" &&
                        updates[0].Value == "12");
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_OnlyWritesForecastMappings()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85", WriteBackTargetValueType.Date));

            var team = new Team { Id = 1, Name = "Team 1" };
            var feature = CreateFeatureWithForecast("F-50", StateCategories.Doing, team, remainingItems: 4, totalItems: 12, daysAt85: 20);
            Hold(portfolio, feature);

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].TargetFieldReference == "Custom.Forecast85");
        }

        [Test]
        public void ResolveWriteBackForTeam_NullConnection_DoesNotThrow()
        {
            var team = new Team
            {
                Id = 1,
                Name = "Team No Connection",
                StoredOn = null!,
            };

            var subject = CreateSubject();

            Assert.DoesNotThrow(() => subject.ResolveWriteBackForTeam(team, team.StoredOn));
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_NullConnection_DoesNotThrow()
        {
            var portfolio = new Portfolio
            {
                Id = 1,
                Name = "Portfolio No Connection",
                StoredOn = null!,
            };

            var subject = CreateSubject();

            await Assert.DoesNotThrowAsync(() => subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio)));
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_NullConnection_DoesNotThrow()
        {
            var portfolio = new Portfolio
            {
                Id = 1,
                Name = "Portfolio No Connection",
                StoredOn = null!,
            };

            var subject = CreateSubject();

            await Assert.ThatAsync(() => ForecastWriteBackOf(subject, portfolio), Throws.Nothing);
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_WorkItemAge_WritesForDoingFeatures()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Portfolio, "Custom.FeatureAge"));

            var team = new Team { Id = 1, Name = "Team 1" };
            var doingFeature = CreateFeature("F-60", StateCategories.Doing, team, remainingItems: 3, totalItems: 5,
                startedDate: FixedNowUtc.AddDays(-8));
            var todoFeature = CreateFeature("F-61", StateCategories.ToDo, team, remainingItems: 5, totalItems: 5);
            Hold(portfolio, doingFeature);
            Hold(portfolio, todoFeature);

            var subject = CreateSubject();

            var plan = await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            AssertPlanned(plan, updates =>
                        updates.Count == 1 &&
                        updates[0].WorkItemId == "F-60" &&
                        updates[0].Value == "9");
        }

        [Test]
        public void ResolveWriteBackForTeam_LogsStartAndCompletion()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var doingItem = CreateWorkItem("701", StateCategories.Doing, team, startedDate: FixedNowUtc.AddDays(-2));
            SetupWorkItemsForTeam(team.Id, [doingItem]);

            var subject = CreateSubject();

            var plan = subject.ResolveWriteBackForTeam(team, team.StoredOn);

            var infoInvocations = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Information)
                .ToList();

            Assert.That(infoInvocations, Has.Count.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void ResolveWriteBackForTeam_MappingWhoseFieldNeverResolved_IsSkippedWithAWarning()
        {
            var team = CreateTeamWithWorkItems();
            team.StoredOn.WriteBackMappingDefinitions.Add(UnresolvedMapping(WriteBackAppliesTo.Team));

            SetupWorkItemsForTeam(team.Id, [CreateWorkItem("101", StateCategories.Doing, team, startedDate: FixedNowUtc.AddDays(-5))]);

            var plan = CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            Assert.That(plan, Is.Empty,
                "A mapping whose field the connection no longer defines has nowhere to write; skipping it beats guessing.");
            AssertWarningLoggedContaining("AdditionalFieldDefinition is not resolved");
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_MappingWhoseFieldNeverResolved_IsSkippedWithAWarning()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(UnresolvedMapping(WriteBackAppliesTo.Portfolio));
            Hold(portfolio, CreateFeature("F-90", StateCategories.Doing, new Team { Id = 1, Name = "Team 1" }, remainingItems: 5, totalItems: 10));

            var plan = await CreateSubject().ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            Assert.That(plan, Is.Empty);
            AssertWarningLoggedContaining("AdditionalFieldDefinition is not resolved");
        }

        /// <summary>
        /// A mapping that outlived the field it pointed at — the shape left behind when an additional
        /// field is removed from the connection but the mapping row is not.
        /// </summary>
        private static WriteBackMappingDefinition UnresolvedMapping(WriteBackAppliesTo appliesTo) => new()
        {
            ValueSource = appliesTo == WriteBackAppliesTo.Team
                ? WriteBackValueSource.WorkItemAgeCycleTime
                : WriteBackValueSource.FeatureSize,
            AppliesTo = appliesTo,
            AdditionalFieldDefinitionId = 4242,
            AdditionalFieldDefinition = null,
            TargetValueType = WriteBackTargetValueType.Date,
        };

        private void AssertWarningLoggedContaining(string expected)
        {
            var warnings = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Warning)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty);

            Assert.That(warnings, Has.One.Contains(expected));
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_SaysWhichPassItRan()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));

            await CreateSubject().ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            // A Portfolio refresh runs two passes over the same items. The log is where an operator
            // tells them apart, so naming the wrong one is a real defect rather than a typo.
            AssertInformationLoggedContaining("feature write-back for portfolio");
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_SaysWhichPassItRan()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85", WriteBackTargetValueType.Date));

            await ForecastWriteBackOf(CreateSubject(), portfolio);

            AssertInformationLoggedContaining("forecast write-back for portfolio");
        }

        private void AssertInformationLoggedContaining(string expected)
        {
            var messages = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Information)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty);

            Assert.That(messages, Has.One.Contains(expected));
        }

        [Test]
        public void ResolveWriteBackForTeam_NoMappings_NeverAsksTheRepositoryForWorkItems()
        {
            var team = CreateTeamWithWorkItems();

            var subject = CreateSubject();

            subject.ResolveWriteBackForTeam(team, team.StoredOn);

            workItemRepositoryMock.Verify(
                r => r.ItemsOfTeam(It.IsAny<int>()),
                Times.Never,
                "A connection with no team-level mapping has nothing to write back, so it must not cost a query.");
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_WorkItemAgeCycleTime_WritesCycleTimeForDoneFeatures()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Portfolio, "Custom.CycleTime"));

            var team = new Team { Id = 1, Name = "Team 1" };
            var doneFeature = CreateFeature("F-70", StateCategories.Done, team, remainingItems: 0, totalItems: 5,
                startedDate: FixedNowUtc.AddDays(-6), closedDate: FixedNowUtc);
            Hold(portfolio, doneFeature);

            var subject = CreateSubject();

            var plan = await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            AssertPlanned(plan, updates =>
                updates.Count == 1 &&
                updates[0].WorkItemId == "F-70" &&
                updates[0].Value == doneFeature.CycleTime(TestToday.Zone).ToString());
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_DateTargetCarryingAFormat_StillWritesTheIsoDate()
        {
            var portfolio = CreatePortfolioWithFeatures();
            // A Date mapping that also carries a format: only FormattedText may honour it, so a build
            // that reads either half of that condition on its own writes the wrong string.
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85",
                    WriteBackTargetValueType.Date, dateFormat: "dd/MM/yyyy"));

            var team = new Team { Id = 1, Name = "Team 1" };
            Hold(portfolio, CreateFeatureWithForecast("F-80", StateCategories.Doing, team, daysAt85: 20));

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            AssertPlanned(plan, updates =>
                updates.Count == 1 &&
                updates[0].Value == FixedNowUtc.Date.AddDays(20).ToString("yyyy-MM-dd"));
        }

        [Test]
        public async Task ResolveForecastWriteBackForPortfolio_FormattedTextCarryingAFormat_WritesThatFormat()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.ForecastPercentile85, WriteBackAppliesTo.Portfolio, "Custom.Forecast85",
                    WriteBackTargetValueType.FormattedText, dateFormat: "dd/MM/yyyy"));

            var team = new Team { Id = 1, Name = "Team 1" };
            Hold(portfolio, CreateFeatureWithForecast("F-81", StateCategories.Doing, team, daysAt85: 20));

            var subject = CreateSubject();

            var plan = await ForecastWriteBackOf(subject, portfolio);

            AssertPlanned(plan, updates =>
                updates.Count == 1 &&
                updates[0].Value == FixedNowUtc.Date.AddDays(20).ToString("dd/MM/yyyy"));
        }

        [Test]
        public async Task ResolveFeatureWriteBackForPortfolio_ExceptionOccurs_LogsWhichPortfolioFailed()
        {
            var portfolio = CreatePortfolioWithFeatures();
            portfolio.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.FeatureSize, WriteBackAppliesTo.Portfolio, "Custom.Size"));

            licenseServiceMock.Setup(l => l.CanUsePremiumFeatures()).Throws(new InvalidOperationException("Licence check unavailable"));

            var subject = CreateSubject();

            await subject.ResolveFeatureWriteBackForPortfolio(portfolio, portfolio.StoredOn, FeaturesHeldBy(portfolio));

            AssertSingleErrorLoggedContaining("Write-back resolution failed for portfolio");
        }

        /// <summary>
        /// The swallowed failure leaves no trace but this line, so the line is the contract.
        /// </summary>
        private void AssertSingleErrorLoggedContaining(string expected)
        {
            var errorInvocations = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Error)
                .ToList();

            Assert.That(errorInvocations, Has.Count.EqualTo(1));
            Assert.That(errorInvocations[0].Arguments[2]?.ToString(), Does.Contain(expected));
        }

        // --- Epic #4127 slice 04 / Story #6015: the risk reaches the board ---
        //
        // The number is written into someone else's tracker, where Lighthouse cannot take it back.
        // So these pin two things above all: that the value is the one the screens show, and that an
        // item the history cannot speak for produces no write at all rather than a confident zero.

        [Test]
        public void ResolveWriteBackForTeam_SleRiskMapping_WritesTheChanceTheScreensShow()
        {
            var team = CreateTeamWithTarget();
            var item = CreateWorkItem("WIP-1", StateCategories.Doing, team, FixedNowUtc.AddDays(-4));
            GivenTheTeamsWorkItems(team, item);
            GivenTheRiskIs(team, ("WIP-1", 86));

            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.SleRisk, WriteBackAppliesTo.Team, "Custom.Risk"));

            var plan = CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            AssertPlanned(plan, updates => updates.Count == 1
                && updates[0].WorkItemId == "WIP-1"
                && updates[0].TargetFieldReference == "Custom.Risk"
                && updates[0].Value == "86");
        }

        [Test]
        public void ResolveWriteBackForTeam_SleRiskMapping_WritesTheBareNumberAndNotAPercentage()
        {
            // The field is the customer's to filter and sort on. An "86%" would make it text.
            var team = CreateTeamWithTarget();
            var item = CreateWorkItem("WIP-1", StateCategories.Doing, team, FixedNowUtc.AddDays(-4));
            GivenTheTeamsWorkItems(team, item);
            GivenTheRiskIs(team, ("WIP-1", 86));

            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.SleRisk, WriteBackAppliesTo.Team, "Custom.Risk"));

            var plan = CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            Assert.That(plan[0].Value, Does.Not.Contain("%").And.Not.Contain("."));
        }

        [Test]
        public void ResolveWriteBackForTeam_InFlightItemTheAnswerOmitted_IsNotWrittenAtAll()
        {
            // Every item the answer lists now carries a number, so the only way to have no value is
            // to be absent from it - an item that started today and has no age yet, for instance.
            //
            // Absent from the round rather than written empty. There is no way to say "no answer" in
            // a tracker field, so an empty write would clear whatever a coach was filtering on and
            // say something louder and less true than leaving it alone.
            var team = CreateTeamWithTarget();
            var answered = CreateWorkItem("WIP-1", StateCategories.Doing, team, FixedNowUtc.AddDays(-4));
            var omitted = CreateWorkItem("WIP-2", StateCategories.Doing, team, FixedNowUtc);
            GivenTheTeamsWorkItems(team, answered, omitted);
            GivenTheRiskIs(team, ("WIP-1", 86));

            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.SleRisk, WriteBackAppliesTo.Team, "Custom.Risk"));

            var plan = CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            AssertPlanned(plan, updates => updates.Count == 1 && updates[0].WorkItemId == "WIP-1");
        }

        [Test]
        public void ResolveWriteBackForTeam_ItemTheAnswerNeverMentioned_IsNotWrittenAtAll()
        {
            // Closed items are among the team's work items and are not in the risk answer, which
            // lists in-flight work only. A risk on finished work would be a claim about nothing.
            var team = CreateTeamWithTarget();
            var closed = CreateWorkItem("DONE-1", StateCategories.Done, team, FixedNowUtc.AddDays(-9), FixedNowUtc.AddDays(-2));
            GivenTheTeamsWorkItems(team, closed);
            GivenTheRiskIs(team);

            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.SleRisk, WriteBackAppliesTo.Team, "Custom.Risk"));

            var plan = CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            Assert.That(plan, Is.Empty);
        }

        [Test]
        public void ResolveWriteBackForTeam_SleRisk_AsksForTheTeamAndChoosesNoWindowOfItsOwn()
        {
            // Write-back used to pick the window: the team's configured start, paired with today as
            // the end. That ran the evidence past the end date a team on fixed throughput dates had
            // configured, and left the screens - which passed the browser's range - computing a
            // different number from the same service for the same item on the same day.
            //
            // Nothing here supplies a window any more, and the signature is what makes that true.
            // Whether the window the service derives is the right one is settled where both callers
            // can be compared against each other, in the acceptance scenarios.
            var team = CreateTeamWithTarget();
            team.UseFixedDatesForThroughput = true;
            team.ThroughputHistoryStartDate = FixedNowUtc.AddDays(-90);
            team.ThroughputHistoryEndDate = FixedNowUtc.AddDays(-60);
            GivenTheTeamsWorkItems(team, CreateWorkItem("WIP-1", StateCategories.Doing, team, FixedNowUtc.AddDays(-4)));
            GivenTheRiskIs(team, ("WIP-1", 50));

            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.SleRisk, WriteBackAppliesTo.Team, "Custom.Risk"));

            CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            sleRiskMock.Verify(s => s.Of(team), Times.Once);
        }

        [Test]
        public void ResolveWriteBackForTeam_SleRiskBesideAnotherSource_ResolvesBothAndAsksOnce()
        {
            // Two mappings, one round. Each field gets its own value, and the history is walked once
            // rather than once per mapping.
            var team = CreateTeamWithTarget();
            GivenTheTeamsWorkItems(team, CreateWorkItem("WIP-1", StateCategories.Doing, team, FixedNowUtc.AddDays(-4)));
            GivenTheRiskIs(team, ("WIP-1", 86));

            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.SleRisk, WriteBackAppliesTo.Team, "Custom.Risk"));
            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            var plan = CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(plan, Has.Count.EqualTo(2));
                Assert.That(plan.Any(u => u.TargetFieldReference == "Custom.Risk" && u.Value == "86"), Is.True,
                    $"Resolved: [{string.Join(", ", plan.Select(u => $"{u.TargetFieldReference}={u.Value}"))}]");
                Assert.That(plan.Any(u => u.TargetFieldReference == "Custom.Age" && u.Value == "5"), Is.True,
                    $"Resolved: [{string.Join(", ", plan.Select(u => $"{u.TargetFieldReference}={u.Value}"))}]");
            }

            sleRiskMock.Verify(s => s.Of(It.IsAny<Team>()), Times.Once);
        }

        [Test]
        public void ResolveWriteBackForTeam_NoSleRiskMapping_NeverAsksForTheRiskAtAll()
        {
            // The read walks the team's whole closed history. A team that never mapped the field
            // should not pay for it on every update.
            var team = CreateTeamWithTarget();
            GivenTheTeamsWorkItems(team, CreateWorkItem("WIP-1", StateCategories.Doing, team, FixedNowUtc.AddDays(-4)));

            team.StoredOn.WriteBackMappingDefinitions.Add(
                CreateMapping(WriteBackValueSource.WorkItemAgeCycleTime, WriteBackAppliesTo.Team, "Custom.Age"));

            CreateSubject().ResolveWriteBackForTeam(team, team.StoredOn);

            sleRiskMock.Verify(s => s.Of(It.IsAny<Team>()), Times.Never);
        }

        private static Team CreateTeamWithTarget()
        {
            var team = CreateTeamWithWorkItems();
            team.ServiceLevelExpectationRange = 10;
            team.ServiceLevelExpectationProbability = 80;
            return team;
        }

        private void GivenTheTeamsWorkItems(Team team, params WorkItem[] workItems)
        {
            workItemRepositoryMock
                .Setup(r => r.ItemsOfTeam(It.IsAny<int>()))
                .Returns(workItems.ToList());
        }

        private void GivenTheRiskIs(Team team, params (string ReferenceId, int Risk)[] answers)
        {
            sleRiskMock
                .Setup(s => s.Of(team))
                // Write-back sends the risk and nothing else, so the disclosure's count is a value
                // these tests are indifferent to. Written as a constant rather than varied, because
                // varying it here would suggest it changes something that it does not.
                .Returns(answers.Select(a => new SleRiskDto(a.ReferenceId, a.Risk, 4, 3)).ToList());
        }

        private static void AssertPlanned(
            IReadOnlyList<WriteBackFieldUpdate> plan,
            Func<IReadOnlyList<WriteBackFieldUpdate>, bool> expectation)
        {
            Assert.That(expectation(plan), Is.True,
                $"Resolved plan did not match: [{string.Join(", ", plan.Select(u => $"{u.WorkItemId}/{u.TargetFieldReference}={u.Value}"))}]");
        }

        /// <param name="zone">
        /// Bug #5567: the instance zone. Defaults to UTC, where an instant and its calendar day always
        /// agree - which is convenient for most of these tests and useless for the ones about a stored
        /// instant, so those pass a real zone.
        /// </param>
        private WriteBackTriggerService CreateSubject(TimeZoneInfo? zone = null)
        {
            return new WriteBackTriggerService(
                licenseServiceMock.Object,
                workItemRepositoryMock.Object,
                sleRiskMock.Object,
                forecastsTheReaderIsShown,
                loggerMock.Object,
                new WriteBackValueCalculator(
                    blackoutPeriodServiceMock.Object,
                    new Lighthouse.Backend.Tests.TestDoubles.FakeLighthouseClock(FixedInstant, zone)));
        }

        private static Team CreateTeamWithWorkItems()
        {
            return new Team
            {
                Id = 1,
                Name = "Test Team",
                StoredOn = new WorkTrackingSystemConnection
                {
                    Id = 10,
                    Name = "Test Connection",
                    WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
                },
            };
        }

        private static Portfolio CreatePortfolioWithFeatures()
        {
            return new Portfolio
            {
                Id = 1,
                Name = "Test Portfolio",
                StoredOn = new WorkTrackingSystemConnection
                {
                    Id = 20,
                    Name = "Test Connection",
                    WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
                },
            };
        }

        private static WorkItem CreateWorkItem(string referenceId, StateCategories stateCategory, Team team,
            DateTime? startedDate = null, DateTime? closedDate = null)
        {
            var stateMap = new Dictionary<StateCategories, string>
            {
                { StateCategories.ToDo, "New" },
                { StateCategories.Doing, "Active" },
                { StateCategories.Done, "Closed" },
            };

            return new WorkItem
            {
                ReferenceId = referenceId,
                Name = $"Work Item {referenceId}",
                State = stateMap.GetValueOrDefault(stateCategory, "Unknown"),
                StateCategory = stateCategory,
                Team = team,
                TeamId = team.Id,
                StartedDate = startedDate,
                ClosedDate = closedDate,
                CreatedDate = startedDate ?? FixedNowUtc.AddDays(-30),
            };
        }

        private static int lastFeatureId;

        private static Feature CreateFeature(string referenceId, StateCategories stateCategory, Team team,
            int remainingItems = 0, int totalItems = 0, DateTime? startedDate = null, DateTime? closedDate = null)
        {
            var feature = new Feature
            {
                // Distinct, because the forecast port answers by the Feature's id.
                Id = Interlocked.Increment(ref lastFeatureId),
                ReferenceId = referenceId,
                Name = $"Feature {referenceId}",
                StateCategory = stateCategory,
                StartedDate = startedDate,
                ClosedDate = closedDate,
                CreatedDate = startedDate ?? FixedNowUtc.AddDays(-30),
            };

            if (totalItems > 0)
            {
                feature.AddOrUpdateWorkForTeam(team, remainingItems, totalItems);
            }

            return feature;
        }

        private static Feature CreateFeatureWithForecast(string referenceId, StateCategories stateCategory, Team team,
            int daysAt50 = -1, int daysAt70 = -1, int daysAt85 = -1, int daysAt95 = -1,
            int remainingItems = 5, int totalItems = 10)
        {
            var feature = CreateFeature(referenceId, stateCategory, team, remainingItems, totalItems);

            var simulationResults = new Dictionary<int, int>();

            var targetPercentiles = new[] { (50, daysAt50), (70, daysAt70), (85, daysAt85), (95, daysAt95) };
            foreach (var (percentile, days) in targetPercentiles)
            {
                if (days >= 0)
                {
                    simulationResults[days] = 100;
                }
            }

            if (simulationResults.Count <= 0)
            {
                return feature;
            }

            var forecast = new WhenForecast
            {
                TeamId = team.Id,
                NumberOfItems = remainingItems,
                FeatureId = feature.Id,
                TotalTrials = 100,
            };

            foreach (var kvp in simulationResults)
            {
                forecast.SimulationResults.Add(new IndividualSimulationResult { Key = kvp.Key, Value = kvp.Value });
            }

            ForecastsArrangedForTheFeatures.CompletionRowsOf(feature).Add(forecast);

            return feature;
        }

        private void SetupWorkItemsForTeam(int teamId, List<WorkItem> workItems)
        {
            workItemRepositoryMock
                .Setup(r => r.ItemsOfTeam(It.IsAny<int>()))
                .Returns(workItems.ToList());
        }

        private static WriteBackMappingDefinition CreateMapping(
            WriteBackValueSource valueSource, WriteBackAppliesTo appliesTo, string fieldReference,
            WriteBackTargetValueType targetValueType = WriteBackTargetValueType.Date, string? dateFormat = null)
        {
            var fieldDef = new AdditionalFieldDefinition
            {
                Id = fieldReference.GetHashCode() & 0x7FFFFFFF,
                DisplayName = fieldReference,
                Reference = fieldReference
            };

            return new WriteBackMappingDefinition
            {
                ValueSource = valueSource,
                AppliesTo = appliesTo,
                AdditionalFieldDefinitionId = fieldDef.Id,
                AdditionalFieldDefinition = fieldDef,
                TargetValueType = targetValueType,
                DateFormat = dateFormat,
            };
        }
    }
}
