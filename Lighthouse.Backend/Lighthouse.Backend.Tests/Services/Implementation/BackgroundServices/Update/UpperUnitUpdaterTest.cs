using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Tests.Services.Implementation.BackgroundServices.Update
{
    public class UpperUnitUpdaterTest : UpdateServiceTestBase
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => FeaturesHeldBy(portfolio.Id);

        private List<Feature> FeaturesHeldBy(int portfolioId) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolioId))];

        private const string ConnectionName = "Company Jira";

        private const string SecretFieldKey = "Personal Access Token";

        private const string UnreadableValue = "unreadable-stored-value";

        private const string RefusalSentence = "Field 'sprnt' does not exist or you do not have permission to view it.";

        private const string ReadFailureSentence =
            "The relation types could not be listed, so the refresh was stopped. Nothing Lighthouse already holds was changed.";

        private const string RefusedQuery = "(project = PROJ AND sprnt is not EMPTY) AND issuetype = \"Epic\"";

        /// <summary>
        /// What a portfolio narrowing on hundreds of projects actually sends. The summary line exists to be
        /// read, and a query of this size pasted into it whole is the thing that makes it unreadable.
        /// </summary>
        private static readonly string EnormousRefusedQuery =
            $"project in ({string.Join(", ", Enumerable.Range(1, 200).Select(number => $"PROJECT{number}"))}) AND issuetype = \"Epic\"";

        private static readonly string[] TheOrderOneRefreshGoesIn = ["fetched", "synced", "saved", "forecast asked for"];

        private Mock<PortfolioRepository> projectRepoMock;
        private Mock<IAppSettingService> appSettingServiceMock;
        private Mock<IUpperUnitRefresh> upperUnitRefreshMock;
        private Mock<IForecastService> forecastServiceMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IDeliveryRepository> deliveryRepositoryMock;
        private Mock<IDeliveryRuleService> deliveryRuleServiceMock;
        private Mock<IDeliverySourceSyncService> deliverySourceSyncServiceMock;
        private Mock<IWriteBackTriggerService> writeBackTriggerServiceMock;
        private Mock<IRefreshLogService> refreshLogServiceMock;
        private Mock<IOrphanedFeatureCleanupService> cleanupServiceMock;
        private Mock<IForecastUpdater> forecastUpdaterMock;
        private Mock<ICryptoService> cryptoServiceMock;
        private Mock<ILogger<UpperUnitUpdater>> loggerMock;

        private Mock<TeamRepository> teamRepoMock;
        private Mock<ITeamDataService> teamDataServiceMock;
        private Mock<ILogger<TeamUpdater>> teamLoggerMock;

        private RefreshLog? recordedRefresh;

        private static readonly string[] BothDependencyPhrases = ["depends on", "is depended on by"];

        private int idCounter;

        [SetUp]
        public void SetUp()
        {
            arrangedFeatures.Clear();

            projectRepoMock = UnitRepositoryDoubles.Portfolios();
            appSettingServiceMock = new Mock<IAppSettingService>();
            forecastServiceMock = new Mock<IForecastService>();
            upperUnitRefreshMock = new Mock<IUpperUnitRefresh>();
            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>()))
                .ReturnsAsync(SyncOutcome.None);
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<UnitItemsRefreshed>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            licenseServiceMock = new Mock<ILicenseService>();
            deliveryRepositoryMock = new Mock<IDeliveryRepository>();
            deliveryRuleServiceMock = new Mock<IDeliveryRuleService>();
            deliverySourceSyncServiceMock = new Mock<IDeliverySourceSyncService>();
            writeBackTriggerServiceMock = new Mock<IWriteBackTriggerService>();
            refreshLogServiceMock = new Mock<IRefreshLogService>();
            cleanupServiceMock = new Mock<IOrphanedFeatureCleanupService>();
            forecastUpdaterMock = new Mock<IForecastUpdater>();
            loggerMock = new Mock<ILogger<UpperUnitUpdater>>();
            teamLoggerMock = new Mock<ILogger<TeamUpdater>>();
            teamRepoMock = UnitRepositoryDoubles.Teams();
            teamDataServiceMock = new Mock<ITeamDataService>();
            teamRepoMock.Setup(x => x.GetAll()).Returns([]);

            // A crypto double with no Read set up hands back null, and null is not what the port promises -
            // the code under test would then be exercised against a shape production can never produce.
            cryptoServiceMock = new Mock<ICryptoService>();
            cryptoServiceMock
                .Setup(x => x.Read(It.IsAny<string>()))
                .Returns((string storedValue) => new SecretReadResult(SecretState.Envelope, storedValue, "current"));

            recordedRefresh = null;
            refreshLogServiceMock
                .Setup(x => x.LogRefreshAsync(It.IsAny<RefreshLog>()))
                .Callback((RefreshLog entry) => recordedRefresh = entry)
                .Returns(Task.CompletedTask);

            SetupServiceProviderMock(cryptoServiceMock.Object);
            SetupServiceProviderMock(teamDataServiceMock.Object);
            SetupServiceProviderMock(Mock.Of<ITrackedWorkItemCount>());
            SetupServiceProviderMock<IUnitReader>(new UnitReader(teamRepoMock.Object, projectRepoMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()));
            SetupServiceProviderMock(TestDoubles.ConnectionsOfTheUnitsRead.Of(teamRepoMock, projectRepoMock));
            SetupServiceProviderMock(appSettingServiceMock.Object);
            SetupServiceProviderMock<IFeatureListReader>(new Lighthouse.Backend.Tests.TestDoubles.FeaturesHeldByTheUpperUnits(id => FeaturesHeldBy(id)));
            var portfolioRepositoryMock = new Mock<IPortfolioRepository>();
            portfolioRepositoryMock.Setup(x => x.FeatureCountOf(It.IsAny<int>())).Returns((int id) => FeaturesHeldBy(id).Count);
            SetupServiceProviderMock(portfolioRepositoryMock.Object);
            SetupServiceProviderMock(forecastServiceMock.Object);
            SetupServiceProviderMock(upperUnitRefreshMock.Object);
            SetupServiceProviderMock(licenseServiceMock.Object);
            SetupServiceProviderMock(deliveryRepositoryMock.Object);
            SetupServiceProviderMock(deliveryRuleServiceMock.Object);
            SetupServiceProviderMock(deliverySourceSyncServiceMock.Object);
            SetupServiceProviderMock(writeBackTriggerServiceMock.Object);
            SetupServiceProviderMock(refreshLogServiceMock.Object);

            SetupRefreshSettings(10, 10);
        }

        [Test]
        public void UpdateProject_TriggersFeatureUpdateForProject()
        {
            var team = CreateTeam();

            var project = CreateProject(team);
            SetupProjects(project);

            var subject = CreateSubject();
            subject.TriggerUpdate(project.Id);

            upperUnitRefreshMock.Verify(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()));
        }

        [Test]
        public void UpdateProject_AsksForAReforecastInsteadOfRunningOneItself()
        {
            var team = CreateTeam();

            var project = CreateProject(team);
            SetupProjects(project);

            var subject = CreateSubject();
            subject.TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                forecastUpdaterMock.Verify(x => x.TriggerUpdate(project.Id), Times.Once);
                forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never,
                    "Forecasting inside the feature refresh is invisible to the check that collapses a bulk refresh into one run, so the portfolio ends up forecast several times over.");
            }
        }

        [Test]
        public void UpdateProject_LeavesAnnouncingTheNewDeliveryDateToTheForecastRun()
        {
            var team = CreateTeam();

            var project = CreateProject(team);
            SetupProjects(project);

            var subject = CreateSubject();
            subject.TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                domainEventDispatcherMock.Verify(
                    x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()),
                    Times.Never,
                    "Announcing here as well as at the end of the forecast run gives one round two announcements, and everything listening - the delivery snapshot above all - records that round twice.");
                domainEventDispatcherMock.Verify(
                    x => x.PublishAsync(It.Is<UnitItemsRefreshed>(e => e.UnitId == project.Id), It.IsAny<CancellationToken>()),
                    Times.Once,
                    "The features pass still has its own announcement; only the forecast one moved.");
            }
        }

        [Test]
        public async Task ExecuteAsync_ReadyToRefresh_RefreshesAllProjectsAsync()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            var subject = CreateSubject();

            await subject.StartAsync(CancellationToken.None);
            await WaitForEnqueue(project.Id);

            Mock.Get(UpdateQueueService).Verify(x => x.EnqueueUpdate(UpdateType.Features, project.Id, It.IsAny<Func<IServiceProvider, Task>>()));
        }

        [Test]
        public async Task ExecuteAsync_PublishesUnitItemsRefreshedAfterUpdate()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);
            var subject = CreateSubject();

            await subject.StartAsync(CancellationToken.None);

            await WaitUntilVerified(() => domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.Is<UnitItemsRefreshed>(e => e.UnitId == project.Id), It.IsAny<CancellationToken>()),
                Times.AtLeastOnce));
        }

        [Test]
        public async Task ExecuteAsync_MultipleProjects_RefreshesAllProjectsAsync()
        {
            var project1 = CreateProject(Now.AddDays(-1));
            var project2 = CreateProject(Now.AddDays(-1));
            SetupProjects(project1, project2);

            var subject = CreateSubject();

            await subject.StartAsync(CancellationToken.None);
            await WaitForEnqueue(project1.Id);
            await WaitForEnqueue(project2.Id);

            Mock.Get(UpdateQueueService).Verify(x => x.EnqueueUpdate(UpdateType.Features, project1.Id, It.IsAny<Func<IServiceProvider, Task>>()));
            Mock.Get(UpdateQueueService).Verify(x => x.EnqueueUpdate(UpdateType.Features, project2.Id, It.IsAny<Func<IServiceProvider, Task>>()));
        }

        [Test]
        public async Task ExecuteAsync_MultipleProjects_RefreshesOnlyProjectsWhereLastRefreshIsOlderThanConfiguredSetting()
        {
            var project1 = CreateProject(Now.AddDays(-1));
            var project2 = CreateProject(Now);

            SetupRefreshSettings(10, 360);

            SetupProjects(project1, project2);

            var subject = CreateSubject();

            await subject.StartAsync(CancellationToken.None);
            await WaitForEnqueue(project1.Id);

            Mock.Get(UpdateQueueService).Verify(x => x.EnqueueUpdate(UpdateType.Features, project1.Id, It.IsAny<Func<IServiceProvider, Task>>()));
            Mock.Get(UpdateQueueService).Verify(x => x.EnqueueUpdate(UpdateType.Features, project2.Id, It.IsAny<Func<IServiceProvider, Task>>()), Times.Never);
        }

        [Test]
        public async Task ExecuteAsync_ShouldBeRefreshed_NoPremiumLicense_MoreThanOneProject_DoesNotRefresh()
        {
            var project = CreateProject(Now.AddDays(-1));

            SetupRefreshSettings(10, 360);

            SetupProjects(project, CreateProject(Now));

            var subject = CreateSubject();

            await subject.StartAsync(CancellationToken.None);

            upperUnitRefreshMock.Verify(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()), Times.Never);
        }

        [Test]
        public async Task ExecuteAsync_ShouldBeRefreshed_PremiumLicense_MoreThanOneProject_Refreshes()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupRefreshSettings(10, 360);
            SetupProjects(project, CreateProject(Now));

            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);

            var subject = CreateSubject();

            await subject.StartAsync(CancellationToken.None);

            await WaitUntilVerified(() => upperUnitRefreshMock.Verify(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()), Times.Once));
        }

        [Test]
        public void UpdateProject_WhenTheStructureLacksTheUnitsLevel_SkipsItWithAWarningInsteadOfCountingItAsRightAboveTheTeams()
        {
            var project = CreateProject(Now.AddDays(-1));
            project.PlaceOnUpperLevel(LevelId.FromNumber(3));
            SetupProjects(project);
            var structure = new Mock<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>();
            structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new Lighthouse.Backend.Modules.OrganisationSetup.Contracts.StructureRead.Migrated(
                new Lighthouse.Backend.Modules.OrganisationSetup.Contracts.OrganisationStructureView(
                [
                    new Lighthouse.Backend.Modules.OrganisationSetup.Contracts.LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                    new Lighthouse.Backend.Modules.OrganisationSetup.Contracts.LevelView(LevelId.Portfolio, 2, "Portfolio", "Portfolios", "Feature", "Features") { UnitCount = 1 },
                ])));
            SetupServiceProviderMock(structure.Object);

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                upperUnitRefreshMock.Verify(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()), Times.Never);
                Assert.That(loggerMock.Invocations.Any(i => i.Arguments[0] is LogLevel.Warning), Is.True, "WHAT: an upper unit on a level the structure lacks was refreshed or skipped silently. WHY: counting it as the level right above the Teams judges it by another level's count. HOW: skip it and log a warning.");
            }
        }

        [Test]
        public void UpdateProject_TriggersDeliveryRuleRecompute()
        {
            var team = CreateTeam();
            var project = CreateProject(team);
            SetupProjects(project);

            var expectedDeliveries = new RecordableDeliveries([]);
            deliveryRepositoryMock.Setup(x => x.GetRecordableByUpperUnit(project.Id)).Returns(expectedDeliveries);

            var subject = CreateSubject();
            subject.TriggerUpdate(project.Id);

            deliveryRuleServiceMock.Verify(x => x.RecomputeRuleBasedDeliveries(project, project.ItsConnection(), expectedDeliveries), Times.Once);
        }

        [Test]
        public void UpdateProject_AsksEveryBoundDeliveryWhatItsSourceNowSays()
        {
            var team = CreateTeam();
            var project = CreateProject(team);
            SetupProjects(project);

            var theDeliveriesTheRefreshMayWriteTo = new RecordableDeliveries([]);
            deliveryRepositoryMock.Setup(x => x.GetRecordableByUpperUnit(project.Id)).Returns(theDeliveriesTheRefreshMayWriteTo);

            CreateSubject().TriggerUpdate(project.Id);

            deliverySourceSyncServiceMock.Verify(
                x => x.ResyncSourceBoundDeliveries(project, project.ItsConnection(), theDeliveriesTheRefreshMayWriteTo), Times.Once);
        }

        /// <summary>
        /// Every neighbour of the source sync is load-bearing and each end of it is pinned here.
        ///
        /// It cannot move above the Feature fetch: it narrows what the source says to the Features this
        /// Portfolio tracks, and the fetch is what brings those in - run first, it would narrow against
        /// last refresh's set. It cannot move below the save: the refresh saves Deliveries once, so a
        /// sync after it would hold the new date in memory, write nothing, and be thrown away with the
        /// scope, leaving the screen on the old date. And it has to precede the forecast, because that
        /// is what raises the event the daily snapshot records the target from - after it, the moved
        /// target would not reach the Delivery's history until the following day.
        /// </summary>
        [Test]
        public void UpdateProject_AsksTheSourcesAfterTheFetchTheyNarrowAgainstAndBeforeTheSaveThatKeepsWhatTheySay()
        {
            var team = CreateTeam();
            var project = CreateProject(team);
            SetupProjects(project);

            deliveryRepositoryMock.Setup(x => x.GetRecordableByUpperUnit(project.Id)).Returns(new RecordableDeliveries([]));

            var whatHappenedInWhatOrder = new List<string>();
            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>()))
                .Callback(() => whatHappenedInWhatOrder.Add("fetched"))
                .ReturnsAsync(SyncOutcome.None);
            deliverySourceSyncServiceMock
                .Setup(x => x.ResyncSourceBoundDeliveries(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<RecordableDeliveries>()))
                .Callback(() => whatHappenedInWhatOrder.Add("synced"))
                .Returns(Task.CompletedTask);
            deliveryRepositoryMock
                .Setup(x => x.TrySaveRecomputedDeliveries())
                .Callback(() => whatHappenedInWhatOrder.Add("saved"))
                .ReturnsAsync(true);
            forecastUpdaterMock
                .Setup(x => x.TriggerUpdate(It.IsAny<int>()))
                .Callback(() => whatHappenedInWhatOrder.Add("forecast asked for"));

            CreateSubject().TriggerUpdate(project.Id);

            Assert.That(whatHappenedInWhatOrder, Is.EqualTo(TheOrderOneRefreshGoesIn));
        }

        [Test]
        public void UpdateProject_SavesDeliveryChanges()
        {
            var team = CreateTeam();
            var project = CreateProject(team);
            SetupProjects(project);

            deliveryRepositoryMock.Setup(x => x.GetRecordableByUpperUnit(project.Id)).Returns(new RecordableDeliveries([]));

            var subject = CreateSubject();
            subject.TriggerUpdate(project.Id);

            deliveryRepositoryMock.Verify(x => x.TrySaveRecomputedDeliveries(), Times.Once);
        }

        [Test]
        public void UpdateProject_ADeliveryWasRetiredWhileTheRefreshWasRunning_LetsTheRefreshFinish()
        {
            var team = CreateTeam();
            var project = CreateProject(team);
            SetupProjects(project);

            deliveryRepositoryMock.Setup(x => x.GetRecordableByUpperUnit(project.Id)).Returns(new RecordableDeliveries([]));
            deliveryRepositoryMock.Setup(x => x.TrySaveRecomputedDeliveries()).ReturnsAsync(false);

            CreateSubject().TriggerUpdate(project.Id);

            Assert.That(recordedRefresh?.Success, Is.True,
                "Somebody retiring a Delivery in the middle of a refresh is ordinary. Reporting the whole refresh " +
                "as failed sends an operator looking for a fault that is not there.");

            forecastUpdaterMock.Verify(x => x.TriggerUpdate(project.Id), Times.Once);
        }

        [Test]
        public void UpdateProject_TriggersFeatureWriteBackForPortfolio()
        {
            var team = CreateTeam();

            var project = CreateProject(team);
            SetupProjects(project);

            var subject = CreateSubject();
            subject.TriggerUpdate(project.Id);

            writeBackTriggerServiceMock.Verify(x => x.ResolveFeatureWriteBackForPortfolio(project, project.ItsConnection(), It.Is<IReadOnlyList<Feature>>(held => held.SequenceEqual(FeaturesHeldBy(project)))), Times.Once);
        }

        [Test]
        public void Update_AfterRefreshCompletes_InvokesOrphanedFeatureCleanup()
        {
            var team = CreateTeam();
            var project = CreateProject(team);
            SetupProjects(project);

            var subject = CreateSubject();
            subject.TriggerUpdate(project.Id);

            cleanupServiceMock.Verify(c => c.CleanupAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_WhenRefreshThrows_StillInvokesCleanup()
        {
            var team = CreateTeam();
            var project = CreateProject(team);
            SetupProjects(project);

            upperUnitRefreshMock
                .Setup(s => s.UpdateFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

            var subject = CreateSubject();

            try
            {
                subject.TriggerUpdate(project.Id);
            }
            catch (InvalidOperationException)
            {
            }
            catch (AggregateException)
            {
            }

            cleanupServiceMock.Verify(c => c.CleanupAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void TriggerUpdate_CredentialCannotBeRead_RecordsTheRefreshAsUnsuccessful()
        {
            var project = SetupPortfolioWhoseCredentialCannotBeRead();

            CreateSubject().TriggerUpdate(project.Id);

            Assert.That(recordedRefresh?.Success, Is.False,
                "A refresh that never reached the work tracking system is not a refresh that worked.");
        }

        [Test]
        public void TriggerUpdate_Cancelled_RecordsTheRefreshAsCancelledRatherThanFailed()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ThrowsAsync(new OperationCanceledException());

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recordedRefresh?.Cancelled, Is.True,
                    "The portfolio half logs its own refresh, so it can report a cancel as a failure "
                    + "independently of the team half.");

                Assert.That(recordedRefresh?.Success, Is.False,
                    "Still not a refresh that finished - a cancelled run counted as successful would "
                    + "inflate the success rate with runs nobody ran.");

                Assert.That(WhatTheRefreshThrew, Is.InstanceOf<OperationCanceledException>(),
                    "Recording the cancel is half of it. Swallowed here the refresh returns as though it "
                    + "finished, and the queue tells the browser the work completed.");
            }
        }

        [Test]
        public void TriggerUpdate_CredentialCannotBeRead_TheReasonNamesTheConnectionAndTheField()
        {
            var project = SetupPortfolioWhoseCredentialCannotBeRead();

            CreateSubject().TriggerUpdate(project.Id);

            var summary = ReadUpdateSummary(loggerMock);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(summary, Does.Contain(ConnectionName),
                    "An operator running several connections needs the reason to say which one to open.");
                Assert.That(summary, Does.Contain(SecretFieldKey),
                    "Without the field, the operator re-enters credentials until the refresh stops failing.");
            }
        }

        [Test]
        public void TriggerUpdate_CredentialCannotBeRead_ThePortfolioAndTheTeamSurfacesSayTheSameThing()
        {
            var project = SetupPortfolioWhoseCredentialCannotBeRead();
            var team = SetupTeamWhoseCredentialCannotBeRead();

            CreateSubject().TriggerUpdate(project.Id);
            CreateTeamSubject().TriggerUpdate(team.Id);

            // Derived, never transcribed: a sentence copied into two test files is exactly the thing that drifts,
            // and an operator who meets two phrasings for one failure has two things to learn instead of one.
            var expected = ReasonProbe.Build(
                CreateUnreadableSecretException(),
                project.StoredOn,
                cryptoServiceMock.Object);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReadReason(loggerMock), Is.EqualTo(expected));
                Assert.That(ReadReason(teamLoggerMock), Is.EqualTo(expected));
            }
        }

        [Test]
        public void TriggerUpdate_CredentialCannotBeRead_TheFailureStillPropagatesAndIsReportedOnce()
        {
            var project = SetupPortfolioWhoseCredentialCannotBeRead();

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheRefreshThrew, Is.InstanceOf<UnreadableSecretException>(),
                    "Swallowing the failure to attach a reason would leave the refresh looking like it merely returned "
                    + "nothing, and every surface reading the outcome would be told it completed.");
                Assert.That(ReadErrors(loggerMock), Is.Empty,
                    "What stopped the refresh is explained on the round's summary line and the failure itself is "
                    + "reported by the queue; a third account of it here is the same broken credential read twice.");
            }
        }

        [Test]
        public async Task ExecuteAsync_PortfolioLastRefreshedExactlyTheConfiguredMinutesAgo_IsRefreshed()
        {
            SetupRefreshSettings(10, 360);
            var project = CreateProject(Now.AddMinutes(-360));
            SetupProjects(project);

            await CreateSubject().StartAsync(CancellationToken.None);

            await WaitForEnqueue(project.Id);
        }

        [Test]
        public void TriggerUpdate_NoPremiumLicense_MoreThanOnePortfolio_RefreshesNothingAndReportsWhy()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project, CreateProject(Now));

            CreateSubject().TriggerUpdate(project.Id);

            var errors = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Error)
                .Select(i => i.Arguments[2]?.ToString());
            using (Assert.EnterMultipleScope())
            {
                upperUnitRefreshMock.Verify(x => x.UpdateFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>()), Times.Never);
                Assert.That(recordedRefresh, Is.Null);
                Assert.That(errors, Is.EqualTo(new[] { $"Skipped Refreshing upper unit {project.Id} because the no Premium License was found and there are already 2 upper units" }));
            }
        }

        [TestCase(101, 1)]
        [TestCase(100, 0)]
        public void TriggerUpdate_RefreshSucceeds_WarnsOnceOnlyWhenThePortfolioHoldsMoreThan100Features(int featureCount, int expectedWarnings)
        {
            var project = CreateProject(Now.AddDays(-1));
            AddFeatures(project, featureCount);
            SetupProjects(project);

            CreateSubject().TriggerUpdate(project.Id);

            var warnings = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Warning)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty)
                .ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(warnings, Has.Count.EqualTo(expectedWarnings));
                if (expectedWarnings > 0)
                {
                    Assert.That(warnings[0], Is.EqualTo(
                        $"Portfolio 'Release 1' ({project.Id}) holds {featureCount} Features after its update, more than 100. "
                        + "Its pages and forecasts get slower; narrowing its query keeps them fast."));
                }
            }
        }

        [Test]
        public void TriggerUpdate_RefreshFails_WarnsNothingAboutSizeEvenForAPortfolioOver100Features()
        {
            var project = CreateProject(Now.AddDays(-1));
            AddFeatures(project, 101);
            SetupProjects(project);
            upperUnitRefreshMock.Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection())).ThrowsAsync(CreateRefusal());

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recordedRefresh?.Success, Is.False, "The refresh has to have run and failed for the silence to mean anything.");
                Assert.That(
                    loggerMock.Invocations.Count(i => i.Arguments[0] is LogLevel.Warning
                        && (i.Arguments[2]?.ToString() ?? string.Empty).Contains("Features after its update", StringComparison.Ordinal)),
                    Is.Zero);
            }
        }

        private void AddFeatures(Portfolio project, int count)
        {
            var team = CreateTeam();
            for (var index = 0; index < count; index++)
            {
                Hold(project, new Feature(team, 1) { Id = idCounter++ });
            }
        }

        [Test]
        public void TriggerUpdate_PortfolioNoLongerExists_DoesNothingAndDoesNotFail()
        {
            SetupProjects(CreateProject(Now));

            CreateSubject().TriggerUpdate(9999);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheRefreshThrew, Is.Null);
                Assert.That(recordedRefresh, Is.Null);
            }
        }

        [Test]
        public void TriggerUpdate_RefreshSucceeds_TellsConnectionHealthItSucceeded()
        {
            var health = new Mock<IConnectionHealthService>();
            health.Setup(x => x.RecordRefreshSucceededAsync(It.IsAny<WorkTrackingSystemConnection>())).Returns(Task.CompletedTask);
            SetupServiceProviderMock(health.Object);
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            CreateSubject().TriggerUpdate(project.Id);

            health.Verify(x => x.RecordRefreshSucceededAsync(project.ItsConnection()), Times.Once);
        }

        [Test]
        public void TriggerUpdate_PortfolioNeedsItemTypes_LeavesItsRefreshLogRowSayingSoWithoutRefreshingIt()
        {
            var project = CreateProject(Now.AddDays(-1));
            project.NeedsItemTypes = true;
            SetupProjects(project);

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                refreshLogServiceMock.Verify(x => x.LogRefreshAsync(It.IsAny<RefreshLog>()), Times.Once);
                Assert.That(recordedRefresh?.Type, Is.EqualTo(RefreshType.Portfolio));
                Assert.That(recordedRefresh?.EntityId, Is.EqualTo(project.Id));
                Assert.That(recordedRefresh?.EntityName, Is.EqualTo(project.Name));
                Assert.That(recordedRefresh?.ItemCount, Is.EqualTo(FeaturesHeldBy(project).Count));
                Assert.That(recordedRefresh?.Mode, Is.EqualTo(SyncMode.Delta));
                Assert.That(recordedRefresh?.RecordsScanned, Is.Zero);
                Assert.That(recordedRefresh?.RecordsFetched, Is.Zero);
                Assert.That(recordedRefresh?.Success, Is.True);
                Assert.That(recordedRefresh?.Cancelled, Is.False);
                Assert.That(recordedRefresh?.Findings, Is.Null);
                Assert.That(ReadReason(loggerMock), Is.EqualTo("needs item types"));
                domainEventDispatcherMock.Verify(
                    x => x.PublishAsync(It.IsAny<UnitItemsRefreshed>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public void TriggerUpdate_RecordsTheRefreshAtTheClocksInstant()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            CreateSubject().TriggerUpdate(project.Id);

            Assert.That(recordedRefresh?.ExecutedAt, Is.EqualTo(Now));
        }

        [Test]
        public void TriggerUpdate_EveryCredentialReads_RecordsSuccessAndSaysNothingAboutEncryption()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            CreateSubject().TriggerUpdate(project.Id);

            var summary = ReadUpdateSummary(loggerMock);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(recordedRefresh?.Success, Is.True);

                Assert.That(recordedRefresh?.Cancelled, Is.False,
                    "Nobody stopped this one. Marked cancelled, every healthy refresh would be excluded "
                    + "from the success rate and the panel would report nothing at all.");
                Assert.That(summary, Does.Not.Contain("reason="),
                    "A healthy refresh has nothing to explain, and a reason on every line is what made these logs unreadable.");
                Assert.That(summary, Does.Not.Contain("encryption").IgnoreCase);
                Assert.That(summary, Does.Not.Contain("credential").IgnoreCase);
            }
        }

        [Test]
        public void TriggerUpdate_TheRefreshFoundSomethingWrongWithASetting_RecordsTheFindingOnItsRow()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);
            var finding = new RefreshFinding(
                RefreshFindingKind.NamedLinkPointsBothWays, RefreshFindingSetting.DependencyField, "Dependency", BothDependencyPhrases);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ReturnsAsync(SyncOutcome.FullSync(2) with { Findings = [finding] });

            CreateSubject().TriggerUpdate(project.Id);

            Assert.That(recordedRefresh?.Findings, Is.EqualTo(new[] { finding }),
                "Refresh History reads the finding off the Portfolio's row, so the row has to carry it.");
        }

        [Test]
        public void TriggerUpdate_ACheapRefresh_LeavesTheFindingsOfItsRowUnsaid()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ReturnsAsync(SyncOutcome.DeltaSync(10, 2));

            CreateSubject().TriggerUpdate(project.Id);

            Assert.That(recordedRefresh?.Findings, Is.Null,
                "A cheap refresh reads only what moved, so it cannot tell a setting is now fine. An empty list "
                + "would say so, and Refresh History would drop the finding the last whole download recorded.");
        }

        [Test]
        public void TriggerUpdate_AWholeDownloadThatFailedPartWay_LeavesTheFindingsOfItsRowUnsaid()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);
            var finding = new RefreshFinding(
                RefreshFindingKind.NamedLinkPointsBothWays, RefreshFindingSetting.DependencyField, "Dependency", BothDependencyPhrases);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ReturnsAsync(SyncOutcome.FullSync(2) with { Findings = [finding] });
            deliverySourceSyncServiceMock
                .Setup(x => x.ResyncSourceBoundDeliveries(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<RecordableDeliveries>()))
                .ThrowsAsync(new InvalidOperationException("the save failed"));

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recordedRefresh?.Success, Is.False);
                Assert.That(recordedRefresh?.Findings, Is.Null,
                    "A refresh that did not finish has not judged the configuration, so it must not replace "
                    + "what the last one that did finish said.");
            }
        }

        [Test]
        public void TriggerUpdate_AWholeDownloadThatFoundNothingWrong_RecordsThatItFoundNothing()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ReturnsAsync(SyncOutcome.FullSync(2));

            CreateSubject().TriggerUpdate(project.Id);

            Assert.That(recordedRefresh?.Findings, Is.Not.Null.And.Empty,
                "A finished whole download that found nothing is what clears a finding once the setting is fixed.");
        }

        [Test]
        public void TriggerUpdate_ConnectorRefusedTheQuery_TheReasonNamesThePortfolioTheAnswerAndTheQuery()
        {
            var project = SetupPortfolioWhoseQueryIsRefused();

            CreateSubject().TriggerUpdate(project.Id);

            var summary = ReadUpdateSummary(loggerMock);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(summary, Does.Contain(project.Name),
                    "An instance refreshing several portfolios at once writes several of these lines, and a "
                    + "refusal that names none of them cannot be paired with the portfolio that caused it.");
                Assert.That(summary, Does.Contain(RefusalSentence),
                    "What the work tracking system said is the only part of the failure anyone can act on - a "
                    + "status code on its own says nothing about what to change.");
                Assert.That(summary, Does.Contain(RefusedQuery),
                    "Without the query, an operator cannot tell which of the configured filters was refused.");
            }
        }

        [Test]
        public void TriggerUpdate_ConnectorRefusedTheQuery_ThePortfolioAndTheTeamSurfacesSayTheSameThing()
        {
            var project = SetupPortfolioWhoseQueryIsRefused();
            var team = SetupTeamWhoseQueryIsRefused();

            CreateSubject().TriggerUpdate(project.Id);
            CreateTeamSubject().TriggerUpdate(team.Id);

            var expected = ReasonProbe.Build(CreateRefusal());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReadReason(loggerMock), Is.EqualTo(expected));
                Assert.That(ReadReason(teamLoggerMock), Is.EqualTo(expected));
            }
        }

        [Test]
        public void TriggerUpdate_ConnectorRefusedTheQuery_TheFailureStillPropagatesAndTheRefreshIsUnsuccessful()
        {
            var project = SetupPortfolioWhoseQueryIsRefused();

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheRefreshThrew, Is.InstanceOf<WorkTrackingRefusedException>(),
                    "Swallowing the failure to attach a reason would leave the refresh looking like it merely "
                    + "returned nothing, and every surface reading the outcome would be told it completed.");
                Assert.That(recordedRefresh?.Success, Is.False,
                    "A refresh the work tracking system refused to run is not a refresh that worked.");
            }
        }

        [Test]
        public void TriggerUpdate_RefusedQueryIsLongerThanALogLine_TheReasonStaysShortEnoughToRead()
        {
            var project = SetupPortfolioWhoseQueryIsRefused(
                new WorkTrackingRefusedException(RefusalSentence, EnormousRefusedQuery, HttpStatusCode.BadRequest));

            CreateSubject().TriggerUpdate(project.Id);

            var reason = ReadReason(loggerMock);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(EnormousRefusedQuery, Has.Length.GreaterThan(1000),
                    "With a query this side of the cut, everything below would hold whatever the code did.");
                Assert.That(reason, Does.Not.Contain(EnormousRefusedQuery),
                    "A query several kilobytes long pasted in whole buries the sentence that says what to change.");
                Assert.That(reason, Has.Length.LessThan(1000),
                    "This is one line in a log an operator scrolls through; it has to end somewhere.");
                Assert.That(reason, Does.Contain(RefusalSentence),
                    "Shortening the query must not cost the sentence that names what was wrong.");
                Assert.That(reason, Does.Contain("project in (PROJECT1,"),
                    "Enough of the query has to survive to tell which of the configured filters was refused.");
            }
        }

        [Test]
        public void TriggerUpdate_RefusalAlreadyNamesTheQuery_TheReasonDoesNotNameItASecondTime()
        {
            var project = SetupPortfolioWhoseQueryIsRefused(new WorkTrackingRefusedException(
                $"The work tracking system answered 400 BadRequest without saying why. Lighthouse asked: {RefusedQuery}",
                RefusedQuery,
                HttpStatusCode.BadRequest));

            CreateSubject().TriggerUpdate(project.Id);

            var reason = ReadReason(loggerMock);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(reason, Does.Contain(RefusedQuery),
                    "Without the query, an operator cannot tell which of the configured filters was refused.");
                Assert.That(HowOftenItNames(RefusedQuery, reason), Is.EqualTo(1),
                    "A connector with nothing but a status code to report names the query in its own sentence. "
                    + "Printed again underneath, one line carries the same query twice.");
            }
        }

        [Test]
        public void TriggerUpdate_ConnectorCouldNotReadWhatTheRefreshNeeds_TheSummarySaysWhyItStopped()
        {
            var project = SetupPortfolioWhoseReadFails();

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ReadReason(loggerMock), Does.Contain(ReadFailureSentence),
                    "A stopped refresh whose summary says nothing leaves the operator guessing whether anything was kept.");
                Assert.That(WhatTheRefreshThrew, Is.InstanceOf<WorkTrackingReadException>(),
                    "Attaching a reason must not swallow the failure, or the refresh reads as one that worked.");
                Assert.That(recordedRefresh?.Success, Is.False);
            }
        }

        [Test]
        public void TriggerUpdate_ConnectorCouldNotReadWhatTheRefreshNeeds_ThePortfolioAndTheTeamSurfacesSayTheSameThing()
        {
            var project = SetupPortfolioWhoseReadFails();
            var team = CreateTeam();
            team.UpdateTime = Now.AddDays(-1);
            teamRepoMock.Setup(x => x.GetAll()).Returns([team]);
            teamRepoMock.Setup(x => x.GetById(team.Id)).Returns(team);
            teamDataServiceMock.Setup(x => x.UpdateTeamData(team.OnItsConnection())).ThrowsAsync(CreateReadFailure());

            CreateSubject().TriggerUpdate(project.Id);
            CreateTeamSubject().TriggerUpdate(team.Id);

            Assert.That(ReadReason(teamLoggerMock), Is.EqualTo(ReadReason(loggerMock)));
        }

        [Test]
        public void TriggerUpdate_JiraCouldNotReadItsWorkItemTypeList_TheReasonSaysSoWithoutSayingWhatWasKept()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);
            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ThrowsAsync(JiraReadException.IssueTypeListRefused(
                    JiraReadException.ReadFor.PortfolioRefresh,
                    System.Net.HttpStatusCode.Forbidden, "{}"));

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    ReadReason(loggerMock),
                    Is.EqualTo("The work tracking system could not be read for this refresh: Lighthouse could not read the list of work item types on this Jira instance, "
                        + "so it cannot tell which type each work item is. Jira answered 403 (Forbidden)."));
                Assert.That(recordedRefresh?.Success, Is.False);
            }
        }

        [Test]
        public void TriggerUpdate_JiraCouldNotReadItsStatusList_TheReasonSaysSoWithoutSayingWhatWasKept()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);
            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ThrowsAsync(JiraReadException.StatusListRefused(JiraReadException.ReadFor.PortfolioRefresh, System.Net.HttpStatusCode.ServiceUnavailable, "{}"));

            CreateSubject().TriggerUpdate(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    ReadReason(loggerMock),
                    Is.EqualTo("The work tracking system could not be read for this refresh: Lighthouse could not read the list of statuses on this Jira instance, "
                        + "so it cannot tell which state each work item is in. Jira answered 503 (ServiceUnavailable)."));
                Assert.That(recordedRefresh?.Success, Is.False);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TriggerUpdate_JiraReportedAnIdItsListLacks_TheReasonNamesTheIdWithoutSayingWhatWasKept(bool statusId)
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);
            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ThrowsAsync(statusId
                    ? JiraReadException.StatusIdNotInList(JiraReadException.ReadFor.PortfolioRefresh, "777")
                    : JiraReadException.IssueTypeIdNotInList(JiraReadException.ReadFor.PortfolioRefresh, "99999"));

            CreateSubject().TriggerUpdate(project.Id);

            var expected = statusId
                ? "Jira reported a status (id 777) that is not in its list of statuses on this Jira instance, so Lighthouse cannot tell which state each work item is in."
                : "Jira reported a work item type (id 99999) that is not in its list of work item types on this Jira instance, so Lighthouse cannot tell which type each work item is.";

            Assert.That(ReadReason(loggerMock), Is.EqualTo("The work tracking system could not be read for this refresh: " + expected));
        }

        private Portfolio SetupPortfolioWhoseReadFails()
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ThrowsAsync(CreateReadFailure());

            return project;
        }

        private static AzureDevOpsReadException CreateReadFailure()
            => new(ConnectionValidationResult.Failure("relation_types_unreadable", ReadFailureSentence));

        private static int HowOftenItNames(string query, string reason)
        {
            var found = 0;

            for (var at = reason.IndexOf(query, StringComparison.Ordinal); at >= 0;
                at = reason.IndexOf(query, at + query.Length, StringComparison.Ordinal))
            {
                found++;
            }

            return found;
        }

        private Portfolio SetupPortfolioWhoseQueryIsRefused()
        {
            return SetupPortfolioWhoseQueryIsRefused(CreateRefusal());
        }

        private Portfolio SetupPortfolioWhoseQueryIsRefused(WorkTrackingRefusedException refusal)
        {
            var project = CreateProject(Now.AddDays(-1));
            SetupProjects(project);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ThrowsAsync(refusal);

            return project;
        }

        private Team SetupTeamWhoseQueryIsRefused()
        {
            var team = CreateTeam();
            team.UpdateTime = Now.AddDays(-1);

            teamRepoMock.Setup(x => x.GetAll()).Returns([team]);
            teamRepoMock.Setup(x => x.GetById(team.Id)).Returns(team);

            teamDataServiceMock
                .Setup(x => x.UpdateTeamData(team.OnItsConnection()))
                .ThrowsAsync(CreateRefusal());

            return team;
        }

        private static WorkTrackingRefusedException CreateRefusal()
        {
            return new WorkTrackingRefusedException(RefusalSentence, RefusedQuery, HttpStatusCode.BadRequest);
        }

        private Portfolio SetupPortfolioWhoseCredentialCannotBeRead()
        {
            var project = CreateProject(Now.AddDays(-1));
            AddUnreadableCredential(project.StoredOn);
            SetupProjects(project);

            upperUnitRefreshMock
                .Setup(x => x.UpdateFeaturesForPortfolio(project.OnItsConnection()))
                .ThrowsAsync(CreateUnreadableSecretException());

            return project;
        }

        private Team SetupTeamWhoseCredentialCannotBeRead()
        {
            var team = CreateTeam();
            team.UpdateTime = Now.AddDays(-1);
            AddUnreadableCredential(team.StoredOn);

            teamRepoMock.Setup(x => x.GetAll()).Returns([team]);
            teamRepoMock.Setup(x => x.GetById(team.Id)).Returns(team);

            teamDataServiceMock
                .Setup(x => x.UpdateTeamData(team.OnItsConnection()))
                .ThrowsAsync(CreateUnreadableSecretException());

            return team;
        }

        private void AddUnreadableCredential(WorkTrackingSystemConnection connection)
        {
            connection.Name = ConnectionName;
            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = SecretFieldKey,
                Value = UnreadableValue,
                IsSecret = true,
            });

            cryptoServiceMock
                .Setup(x => x.Read(UnreadableValue))
                .Returns(new SecretReadResult(SecretState.Unreadable, null, "retired"));
        }

        private static UnreadableSecretException CreateUnreadableSecretException()
        {
            return new UnreadableSecretException(SecretState.Unreadable, "retired");
        }

        private static string ReadUpdateSummary(Mock loggerMock)
        {
            var summary = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Information)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty)
                .SingleOrDefault(message => message.Contains("Update completed", StringComparison.Ordinal));

            Assert.That(summary, Is.Not.Null, "The summary line is the record an operator reads for a finished refresh.");

            return summary!;
        }

        private static string ReadReason(Mock loggerMock)
        {
            const string marker = "reason=";

            var summary = ReadUpdateSummary(loggerMock);
            var reasonStart = summary.IndexOf(marker, StringComparison.Ordinal);

            Assert.That(reasonStart, Is.GreaterThanOrEqualTo(0),
                "A refresh that stopped before it finished has something to explain.");

            return summary[(reasonStart + marker.Length)..];
        }

        private static List<string> ReadErrors(Mock loggerMock)
        {
            return loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Error)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty)
                .ToList();
        }

        private TeamUpdater CreateTeamSubject()
        {
            return new TeamUpdater(teamLoggerMock.Object, ServiceScopeFactory, UpdateQueueService, Time);
        }

        private Task WaitForEnqueue(int projectId)
        {
            return WaitUntilVerified(() => Mock.Get(UpdateQueueService).Verify(x => x.EnqueueUpdate(UpdateType.Features, projectId, It.IsAny<Func<IServiceProvider, Task>>())));
        }

        private void SetupProjects(params Portfolio[] projects)
        {
            projectRepoMock.Setup(x => x.GetAll()).Returns(projects);

            // The levels are not built here, so the Portfolios the repository holds are the units the structure counts.
            var notBuilt = new Mock<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>();
            notBuilt.Setup(query => query.Structure(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Lighthouse.Backend.Modules.OrganisationSetup.Contracts.StructureRead.NotMigrated(PortfolioCount: projects.Length));
            SetupServiceProviderMock(notBuilt.Object);

            foreach (var project in projects)
            {
                projectRepoMock.Setup(x => x.GetById(project.Id)).Returns(project);
            }
        }

        private void SetupRefreshSettings(int interval, int refreshAfter)
        {
            var refreshSettings = new RefreshSettings { Interval = interval, RefreshAfter = refreshAfter, StartDelay = 0 };
            appSettingServiceMock.Setup(x => x.GetFeatureRefreshSettings()).Returns(refreshSettings);
        }


        private Team CreateTeam()
        {
            var team = new Team { Name = "Team", Id = idCounter++ };

            team.WorkItemTypes.Add("User Story");

            var workTrackingConnection = new WorkTrackingSystemConnection { Id = 1, WorkTrackingSystem = WorkTrackingSystems.Jira };
            team.StoredOn = workTrackingConnection;

            return team;
        }

        private Portfolio CreateProject(params Team[] teams)
        {
            return CreateProject(Now, teams);
        }

        private Portfolio CreateProject(DateTime lastUpdateTime, params Team[] teams)
        {
            var portfolio = new Portfolio
            {
                Id = idCounter++,
                Name = "Release 1",
            };

            foreach (var team in teams)
            {
                var feature = new Feature(team, 12) { Id = idCounter++ };
                Hold(portfolio, feature);
            }

            portfolio.WorkItemTypes.Add("Feature");

            var workTrackingConnection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
            portfolio.StoredOn = workTrackingConnection;

            portfolio.UpdateTime = lastUpdateTime;

            return portfolio;
        }

        private UpperUnitUpdater CreateSubject()
        {
            return new UpperUnitUpdater(loggerMock.Object, ServiceScopeFactory, UpdateQueueService, cleanupServiceMock.Object, domainEventDispatcherMock.Object, forecastUpdaterMock.Object, Time);
        }
    }
}
