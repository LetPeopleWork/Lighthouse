using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Background;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Models.WriteBack;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Application;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using System.Collections.Concurrent;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Background
{
    public class ForecastUpdaterTest : UpdateServiceTestBase
    {
        private readonly List<Feature> arrangedFeatures = [];

        private void Hold(Portfolio portfolio, Feature feature)
        {
            feature.IsHeldBy(portfolio);
            arrangedFeatures.Add(feature);
        }

        private List<Feature> FeaturesHeldBy(Portfolio portfolio) => [.. arrangedFeatures.Where(feature => feature.UpperUnits.Exists(owner => owner.Id == portfolio.Id))];

        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<ILicenseService> licenseServiceMock;
        private Mock<IAppSettingService> appSettingServiceMock;
        private Mock<IForecastService> forecastServiceMock;
        private Mock<IWriteBackTriggerService> writeBackTriggerServiceMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;
        private Mock<IUpdateStatusStore> updateStatusStoreMock;
        private InProcessUpdateStatusStore inProcessUpdateStatusStore;
        private UpdateCancellationContext cancellationContext;
        private Mock<ILogger<ForecastUpdater>> loggerMock;
        private Mock<IPortfolioRepository> forecastInputsMock;

        private Mock<IFeatureWorkReader> featureWorkMock;
        private Mock<IForecastInputFingerprintStore> fingerprintStoreMock = null!;

        private Mock<IFeatureRepository> featureRepositoryMock;

        private Mock<IItemForecastStore> itemForecastStoreMock;
        private ForecastLane forecastLane;
        private Mock<IHostApplicationLifetime> lighthouseLifetime;

        private int idCounter = 0;

        private static readonly string[] WriteBackThenEventDispatchOrder = ["forecastWriteBack", "forecastsUpdatedEvent"];

        private static readonly string[] WriteBackThenEventDispatchThenRecordOrder = ["forecastWriteBack", "forecastsUpdatedEvent", "recordInputs"];

        private static readonly string[] ConfirmThenWriteBackThenEventDispatchOrder = ["confirmForecasts", "forecastWriteBack", "forecastsUpdatedEvent"];

        private static readonly int[] TheFeaturesTheSkippedForecastRead = [3, 7, 12];

        private const string TheRunMark = "computing:5d0c3b7a9e1f4a2c8b6d0e2f4a6c8e1b";

        private const string InputsNotRecorded = "not recorded";

        private const int SlowForecastMilliseconds = 60;

        private const int ShortestCredibleDurationMilliseconds = 25;

        private const int TeamOutsideThePortfolioId = 98;

        private const int PortfolioRefreshedElsewhereId = 99;

        private static readonly DateOnly InstanceDay = new(2026, 3, 9);

        [SetUp]
        public void Setup()
        {
            arrangedFeatures.Clear();

            WriteBackCollectorMock.Reset();
            WriteBackCollectorMock.Setup(c => c.FlushAsync()).ReturnsAsync([]);
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionReaderMock
                .Setup(x => x.Find(TheConnectionId))
                .Returns(ConnectionMappingAForecast());
            licenseServiceMock = new Mock<ILicenseService>();
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(true);
            appSettingServiceMock = new Mock<IAppSettingService>();
            forecastServiceMock = ForecastServiceDoubles.AnsweringComputed();
            writeBackTriggerServiceMock = new Mock<IWriteBackTriggerService>();
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            updateStatusStoreMock = new Mock<IUpdateStatusStore>();
            cancellationContext = new UpdateCancellationContext();
            loggerMock = new Mock<ILogger<ForecastUpdater>>();
            inProcessUpdateStatusStore = new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), Clocks.SystemUtc);

            SetupServiceProviderMock(appSettingServiceMock.Object);
            forecastInputsMock = new Mock<IPortfolioRepository>();
            fingerprintStoreMock = new Mock<IForecastInputFingerprintStore>();
            fingerprintStoreMock
                .Setup(x => x.TrySet(It.IsAny<UnitId>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            featureWorkMock = new Mock<IFeatureWorkReader>();
            featureWorkMock
                .Setup(x => x.TeamIdsOf(It.IsAny<int>()))
                .Returns((int portfolioId) => forecastInputsMock.Object.OneWithoutForecasts(portfolioId) is { } portfolio ? Feature.LeafUnitIdsOf(FeaturesHeldBy(portfolio)).ToList() : []);

            itemForecastStoreMock = new Mock<IItemForecastStore>();
            featureRepositoryMock = new Mock<IFeatureRepository>();
            featureRepositoryMock
                .Setup(x => x.FeaturesOfUpperUnit(It.IsAny<int>()))
                .Returns([]);
            itemForecastStoreMock
                .Setup(x => x.ConfirmForecastsAsOf(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            SetupServiceProviderMock(connectionReaderMock.Object);
            SetupServiceProviderMock(licenseServiceMock.Object);
            SetupServiceProviderMock(forecastInputsMock.Object);
            SetupServiceProviderMock(featureWorkMock.Object);
            SetupServiceProviderMock(fingerprintStoreMock.Object);
            SetupServiceProviderMock(featureRepositoryMock.Object);
            SetupServiceProviderMock<IFeatureListReader>(featureRepositoryMock.Object);
            SetupServiceProviderMock(itemForecastStoreMock.Object);
            SetupServiceProviderMock(forecastServiceMock.Object);
            SetupServiceProviderMock(writeBackTriggerServiceMock.Object);
            SetupServiceProviderMock<ILighthouseClock>(new FakeLighthouseClock(new DateTimeOffset(InstanceDay, new TimeOnly(10, 0), TimeSpan.Zero)));

            forecastLane = new ForecastLane(new ForecastSimulationLimits(1, 1) { CoresSeen = 8 });
            SetupServiceProviderMock(forecastLane);

            lighthouseLifetime = new Mock<IHostApplicationLifetime>();
            SetupServiceProviderMock(lighthouseLifetime.Object);
        }

        [TearDown]
        public void TearDown()
        {
            forecastLane.Dispose();
        }

        [Test]
        public void Update_ShouldDoNothing_WhenProjectNotFound()
        {
            // Arrange
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(It.IsAny<int>())).Returns((Portfolio)null);

            var subject = CreateSubject();

            // Act
            subject.TriggerUpdate(1);

            // Assert
            forecastInputsMock.Verify(x => x.OneWithoutForecasts(It.IsAny<int>()), Times.AtLeastOnce);
            fingerprintStoreMock.Verify(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()), Times.Never);
            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void Update_ShouldCallUpdateForecastsForProject_WhenProjectIsFound()
        {
            // Arrange
            var project = CreatePortfolio();

            forecastInputsMock.Setup(x => x.OneWithoutForecasts(project.Id)).Returns(project);

            var subject = CreateSubject();

            // Act
            subject.TriggerUpdate(project.Id);

            // Assert
            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(project, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }
        
        [Test]
        public void Update_ShouldForecastForTheInstanceDayTheClockReports()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, InstanceDay, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_ShouldTriggerForecastWriteBackForPortfolio_WhenProjectIsFound()
        {
            var portfolio = CreatePortfolio();

            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            var subject = CreateSubject();

            subject.TriggerUpdate(portfolio.Id);

            writeBackTriggerServiceMock.Verify(x => x.ResolveForecastWriteBackForPortfolio(TheWriteBackPortfolioOf(portfolio), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()), Times.Once);
        }

        [Test]
        public void Update_ShouldAskForThePortfoliosConnectionOnceAndHandThatConnectionToTheWriteBack_WhenTheRoundWritesBack()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            var connectionRead = ConnectionMappingAForecast();
            connectionReaderMock.Setup(x => x.Find(TheConnectionId)).Returns(connectionRead);
            var handedToTheWriteBack = new List<WorkTrackingSystemConnection>();
            writeBackTriggerServiceMock
                .Setup(x => x.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()))
                .Callback((Portfolio _, WorkTrackingSystemConnection connection, IReadOnlyList<Feature> _) => handedToTheWriteBack.Add(connection))
                .Returns(Task.FromResult<IReadOnlyList<WriteBackFieldUpdate>>([]));

            CreateSubject().TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                connectionReaderMock.Verify(x => x.Find(TheConnectionId), Times.Once, "WHAT: the round asked for the Portfolio's connection other than once. WHY: every extra ask is a database read per Portfolio. HOW: read the connection once and hand it to the write-back.");
                Assert.That(handedToTheWriteBack, Is.EqualTo(new[] { connectionRead }).Using<WorkTrackingSystemConnection>(ReferenceEquals), "WHAT: the write-back did not get, exactly once, the connection the round read. WHY: a copy, a null or another connection would stage fields from the wrong mappings. HOW: hand the connection that was read to the write-back.");
            }
        }

        [Test]
        public void Update_ShouldResolveWriteBackAgainstTheMappingsAndForecastsStoredAfterTheRound()
        {
            var portfolio = CreatePortfolio();
            var storedFeature = new Feature { Name = "Stored", Id = idCounter++ };
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            featureRepositoryMock.Setup(x => x.FeaturesOfUpperUnit(portfolio.Id)).Returns([storedFeature]);

            Portfolio? resolved = null;
            WorkTrackingSystemConnection? resolvedConnection = null;
            IReadOnlyList<Feature>? resolvedFeatures = null;
            writeBackTriggerServiceMock
                .Setup(x => x.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()))
                .Callback((Portfolio given, WorkTrackingSystemConnection connection, IReadOnlyList<Feature> features) => { resolved = given; resolvedConnection = connection; resolvedFeatures = features; })
                .Returns(Task.FromResult<IReadOnlyList<WriteBackFieldUpdate>>([]));

            CreateSubject().TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resolved?.Id, Is.EqualTo(portfolio.Id));
                Assert.That(resolvedFeatures, Has.Exactly(1).SameAs(storedFeature));
                Assert.That(resolvedFeatures, Has.Count.EqualTo(1));
                Assert.That(resolvedConnection?.WriteBackMappingDefinitions, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void Update_ShouldReadNoFeaturesForWriteBack_WhenTheConnectionMapsNoForecast()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            connectionReaderMock.Setup(x => x.Find(TheConnectionId)).Returns(ConnectionMappingNoForecast());

            CreateSubject().TriggerUpdate(portfolio.Id);

            featureRepositoryMock.Verify(x => x.FeaturesOfUpperUnit(It.IsAny<int>()), Times.Never);
            writeBackTriggerServiceMock.Verify(x => x.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()), Times.Never);
            domainEventDispatcherMock.Verify(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_ShouldStageTheConnectionItReadTheMappingsFrom()
        {
            var portfolio = CreatePortfolio();
            var loadedConnection = ConnectionMappingAForecast();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            connectionReaderMock.Setup(x => x.Find(TheConnectionId)).Returns(loadedConnection);
            writeBackTriggerServiceMock
                .Setup(x => x.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()))
                .ReturnsAsync((IReadOnlyList<WriteBackFieldUpdate>)[new WriteBackFieldUpdate { WorkItemId = "PLAT-1", TargetFieldReference = "customfield_10042", Value = "2026-11-30" }]);

            CreateSubject().TriggerUpdate(portfolio.Id);

            WriteBackCollectorMock.Verify(
                x => x.Stage(It.Is<WorkTrackingSystemConnection>(staged => ReferenceEquals(staged, loadedConnection)), It.Is<IReadOnlyList<WriteBackFieldUpdate>>(updates => updates.Count == 1)),
                Times.Once);
        }

        [Test]
        public void Update_ShouldStillAnnounceAndRecordItsInputsAndStageNothing_WhenTheFeaturesCannotBeRead()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));
            featureRepositoryMock.Setup(x => x.FeaturesOfUpperUnit(It.IsAny<int>())).Throws(new InvalidOperationException("database is locked"));
            var recorded = CaptureTheFinishedRound();

            CreateSubject().TriggerUpdate(portfolio.Id);

            VerifyTheRoundSurvivedAWriteBackThatCouldNotBeRead(portfolio, recorded);
        }

        [Test]
        public void Update_ShouldStillAnnounceAndRecordItsInputsAndStageNothing_WhenTheConnectionCannotBeRead()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));
            connectionReaderMock.Setup(x => x.Find(TheConnectionId)).Throws(new InvalidOperationException("database is locked"));
            var recorded = CaptureTheFinishedRound();

            CreateSubject().TriggerUpdate(portfolio.Id);

            VerifyTheRoundSurvivedAWriteBackThatCouldNotBeRead(portfolio, recorded);
        }

        [Test]
        public void Update_ShouldStopTheRound_WhenReadingTheFeaturesForWriteBackIsCancelled()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            featureRepositoryMock.Setup(x => x.FeaturesOfUpperUnit(It.IsAny<int>())).Throws(new OperationCanceledException());

            CreateSubject().TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheRefreshThrew, Is.InstanceOf<OperationCanceledException>());
                domainEventDispatcherMock.Verify(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public void Update_ShouldReadNoFeaturesForWriteBack_WhenTheLicenceDoesNotAllowIt()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            licenseServiceMock.Setup(x => x.CanUsePremiumFeatures()).Returns(false);

            CreateSubject().TriggerUpdate(portfolio.Id);

            featureRepositoryMock.Verify(x => x.FeaturesOfUpperUnit(It.IsAny<int>()), Times.Never);
            writeBackTriggerServiceMock.Verify(x => x.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()), Times.Never);
        }

        [Test]
        public void Update_ShouldNotTriggerWriteBack_WhenProjectNotFound()
        {
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(It.IsAny<int>())).Returns((Portfolio)null);

            var subject = CreateSubject();

            subject.TriggerUpdate(1);

            writeBackTriggerServiceMock.Verify(x => x.ResolveForecastWriteBackForPortfolio(It.IsAny<Portfolio>(), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()), Times.Never);
        }

        [Test]
        public void Update_ShouldHandleException_WhenUpdateForecastsForProjectThrows()
        {
            // Arrange
            var portfolio = CreatePortfolio();

            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            forecastServiceMock.Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ThrowsAsync(new Exception("Test exception"));

            var subject = CreateSubject();

            // Act & Assert
            Assert.DoesNotThrow(() => subject.TriggerUpdate(portfolio.Id));
            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_ShouldPublishPortfolioForecastsUpdatedExactlyOnce_AfterForecastWriteBack()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            var dispatchSequence = new List<string>();
            writeBackTriggerServiceMock
                .Setup(x => x.ResolveForecastWriteBackForPortfolio(TheWriteBackPortfolioOf(portfolio), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()))
                .Callback(() => dispatchSequence.Add("forecastWriteBack"))
                .Returns(Task.FromResult<IReadOnlyList<WriteBackFieldUpdate>>([]));
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.Is<PortfolioForecastsUpdated>(e => e.PortfolioId == portfolio.Id), It.IsAny<CancellationToken>()))
                .Callback(() => dispatchSequence.Add("forecastsUpdatedEvent"))
                .Returns(Task.CompletedTask);

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            domainEventDispatcherMock.Verify(x => x.PublishAsync(It.Is<PortfolioForecastsUpdated>(e => e.PortfolioId == portfolio.Id), It.IsAny<CancellationToken>()), Times.Once);
            Assert.That(dispatchSequence, Is.EqualTo(WriteBackThenEventDispatchOrder));
        }

        [Test]
        public void Update_ShouldNotPublishPortfolioForecastsUpdated_WhenProjectNotFound()
        {
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(It.IsAny<int>())).Returns((Portfolio)null);

            var subject = CreateSubject();

            subject.TriggerUpdate(1);

            domainEventDispatcherMock.Verify(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void Update_ShouldRecordRefreshLogForForecast_WhenPortfolioIsFound()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.Round.PortfolioId, Is.EqualTo(portfolio.Id));
                Assert.That(recorded.Round.PortfolioName, Is.EqualTo(portfolio.Name));
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Succeeded));

                Assert.That(recorded.Round.Outcome, Is.Not.EqualTo(ForecastRoundFinished.RoundOutcome.Cancelled),
                    "Nobody stopped this one. Marked cancelled, every healthy forecast would be excluded "
                    + "from the success rate and the panel would report nothing at all.");
            }
        }

        [Test]
        public void Update_RecordsTheForecastAtTheClocksInstant()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            var recorded = CaptureTheFinishedRound();

            CreateSubject().TriggerUpdate(portfolio.Id);

            Assert.That(recorded.Round.FinishedAt, Is.EqualTo(Now));
        }

        [Test]
        public void Update_ShouldRecordHowLongTheForecastRan()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .Returns(async () =>
                {
                    await Task.Delay(SlowForecastMilliseconds, CancellationToken.None);
                    return ForecastServiceDoubles.Computed;
                });

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            Assert.That(recorded.Round.DurationMs, Is.GreaterThanOrEqualTo(ShortestCredibleDurationMilliseconds));
        }

        [Test]
        public void Update_ShouldRecordUnsuccessfulRefreshLog_WhenForecastThrows()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new Exception("Test exception"));

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.Round.PortfolioId, Is.EqualTo(portfolio.Id));
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Failed));
            }
        }

        [Test]
        public void Update_ShouldRecordTheRefreshAsCancelled_WhenTheForecastIsStopped()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastIsStopped();

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Cancelled),
                    "The forecast reports how its own round ended, so this half can tell a cancel from a failure whatever "
                    + "the team and portfolio halves do.");

                Assert.That(recorded.Round.Outcome, Is.Not.AnyOf(ForecastRoundFinished.RoundOutcome.Succeeded, ForecastRoundFinished.RoundOutcome.Skipped),
                    "Still not a refresh that finished - the forecast it was asked for never ran.");

                Assert.That(WhatTheRefreshThrew, Is.InstanceOf<OperationCanceledException>(),
                    "Recording the cancel is half of it. Swallowed here the forecast returns as though it "
                    + "finished, and the queue tells the browser the work completed.");
            }
        }

        [Test]
        public void Update_ShouldRecordAFailureNotACancel_WhenACancellationArrivesThatNobodyAskedFor()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new TaskCanceledException("A call inside the forecast timed out."));

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.Round.Outcome, Is.Not.EqualTo(ForecastRoundFinished.RoundOutcome.Cancelled),
                    "Nobody stopped this forecast, and the queue reports it as failed; the refresh history must agree.");
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Failed));
                Assert.That(ReadUpdateSummary(), Does.Contain(" | forecast=failed after "));
                Assert.That(WhatTheRefreshThrew, Is.InstanceOf<OperationCanceledException>(),
                    "Lighthouse is not stopping either, so nothing explains the cancellation and the queue must see the failure.");
            }
        }

        [Test]
        public void Update_ShouldEndWithoutAFailureAndSaySo_WhenLighthouseStopsDuringTheForecast()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            lighthouseLifetime.SetupGet(x => x.ApplicationStopping).Returns(new CancellationToken(canceled: true));
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .Returns((Portfolio _, DateOnly _, CancellationToken stop) => stop.IsCancellationRequested
                    ? Task.FromCanceled<ForecastRunOutcome>(stop)
                    : Task.FromResult(ForecastServiceDoubles.Computed));

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            var informationLines = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Information)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Cancelled), "The forecast was handed a stop that Lighthouse stopping should have raised.");
                Assert.That(WhatTheRefreshThrew, Is.Null, "A forecast stopped because Lighthouse is stopping did not fail, and the queue must not read it as failed.");
                Assert.That(informationLines, Has.Some.Contains("because Lighthouse is stopping"));
            }
        }

        [Test]
        public void TriggerUpdate_ShouldNotAskForASecondForecast_WhenOneIsAlreadyHeld()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            Mock.Get(UpdateQueueService)
                .Setup(x => x.IsHeld(new UpdateKey(UpdateType.Forecasts, portfolio.Id)))
                .Returns(true);

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void Update_ShouldHoldTheWaitingForecastAgain_WhenAForecastJoinedTheQueueWhileItWaited()
        {
            var team = new Team { Name = "Sibling Team", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            var teamKey = new UpdateKey(UpdateType.Team, team.Id);
            var forecastKey = new UpdateKey(UpdateType.Forecasts, portfolio.Id);
            var teamStillQueued = true;
            var forecastQueued = false;
            updateStatusStoreMock
                .Setup(x => x.HasQueuedWork(It.Is<IReadOnlyCollection<UpdateKey>>(keys => keys.Contains(teamKey))))
                .Returns(() => teamStillQueued);
            updateStatusStoreMock
                .Setup(x => x.HasQueuedWork(It.Is<IReadOnlyCollection<UpdateKey>>(keys => keys.Contains(forecastKey))))
                .Returns(() => forecastQueued);
            var holds = new List<(IReadOnlyCollection<UpdateKey> WaitingOn, Action Release)>();
            Mock.Get(UpdateQueueService)
                .Setup(x => x.HoldUntilQueuedWorkClears(forecastKey, It.IsAny<IReadOnlyCollection<UpdateKey>>(), It.IsAny<Action>()))
                .Callback((UpdateKey _, IReadOnlyCollection<UpdateKey> waitingOn, Action release) => holds.Add((waitingOn, release)));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            teamStillQueued = false;
            forecastQueued = true;
            holds[0].Release();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(holds, Has.Count.EqualTo(2), "The waiting forecast ran instead of waiting for the forecast queued meanwhile.");
                Assert.That(holds[^1].WaitingOn, Does.Contain(forecastKey));
                forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public void Update_ShouldSayTheForecastWasCancelled_InTheSummaryLine_WhenTheForecastIsStopped()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastIsStopped();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            Assert.That(ReadUpdateSummary(), Does.Contain(" | forecast=cancelled after "),
                "An operator who stopped a forecast would otherwise read that it broke.");
        }

        [Test]
        public void Update_ShouldNotForecastYet_WhenSiblingTeamIsStillWaitingToRefresh()
        {
            var team = new Team { Name = "Sibling Team", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            updateStatusStoreMock
                .Setup(x => x.HasQueuedWork(It.Is<IReadOnlyCollection<UpdateKey>>(keys => keys.Contains(new UpdateKey(UpdateType.Team, team.Id)))))
                .Returns(true);

            var subject = CreateSubject();

            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void Update_ShouldForecast_WhenNoTeamOfThePortfolioIsWaitingToRefresh()
        {
            var team = new Team { Name = "Sibling Team", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            updateStatusStoreMock
                .Setup(x => x.HasQueuedWork(It.IsAny<IReadOnlyCollection<UpdateKey>>()))
                .Returns(false);

            var subject = CreateSubject();

            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_ShouldForecast_WhenTheOnlyTeamOfThePortfolioHasNothingPending()
        {
            var team = new Team { Name = "Only Team", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            var subject = CreateSubject(inProcessUpdateStatusStore);

            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        // A team announces that it finished refreshing from inside its own update run, so at the moment the
        // forecast is asked for, that team's key still reads as running. It only ever goes back to queued
        // after the run has ended, and then only when another refresh for it was folded into the first.
        [Test]
        public void Update_ShouldForecast_WhenTheTeamThatAskedForItIsStillRunningItsOwnRefresh()
        {
            var team = new Team { Name = "Refreshing Team", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            RecordUpdate(UpdateType.Team, team.Id, UpdateProgress.InProgress);

            var subject = CreateSubject(inProcessUpdateStatusStore);

            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_ShouldForecast_WhenTheQueuedWorkBelongsToTeamsThatDoNotWorkOnThePortfolio()
        {
            var team = new Team { Name = "Refreshing Team", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            RecordUpdate(UpdateType.Team, team.Id, UpdateProgress.InProgress);
            RecordUpdate(UpdateType.Team, TeamOutsideThePortfolioId, UpdateProgress.Queued);
            RecordUpdate(UpdateType.Features, PortfolioRefreshedElsewhereId, UpdateProgress.Queued);

            var subject = CreateSubject(inProcessUpdateStatusStore);

            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_ShouldForecastBothPortfolios_WhenTheSameTeamWorksOnTwoOfThem()
        {
            var team = new Team { Name = "Shared Team", Id = 42 };
            var firstPortfolio = CreatePortfolioWorkedOnBy(team);
            var secondPortfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(firstPortfolio.Id)).Returns(firstPortfolio);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(secondPortfolio.Id)).Returns(secondPortfolio);

            RecordUpdate(UpdateType.Team, team.Id, UpdateProgress.InProgress);

            var subject = CreateSubject(inProcessUpdateStatusStore);

            subject.TriggerUpdate(firstPortfolio.Id);
            subject.TriggerUpdate(secondPortfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(firstPortfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(secondPortfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void Update_ShouldForecast_WhenTheOrderOfTheFeaturesChanged()
        {
            var firstFeature = CreateFeatureWorkedOnBy(new Team { Name = "Team On The First Feature", Id = 42 });
            var secondFeature = CreateFeatureWorkedOnBy(new Team { Name = "Team On The Second Feature", Id = 43 });
            var portfolio = CreatePortfolio(firstFeature, secondFeature);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            Hold(portfolio, secondFeature);
            Hold(portfolio, firstFeature);

            var subject = CreateSubject(inProcessUpdateStatusStore);

            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task Update_ShouldStillForecast_WhenTheLastTeamOfThePortfolioFailsToRefresh()
        {
            var firstTeam = new Team { Name = "First Team", Id = 42 };
            var lastTeam = new Team { Name = "Last Team", Id = 43 };
            var portfolio = CreatePortfolio(CreateFeatureWorkedOnBy(firstTeam), CreateFeatureWorkedOnBy(lastTeam));
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            using var updateQueue = CreateRealUpdateQueue();

            var firstTeamHasFinished = new TaskCompletionSource();
            updateQueue.EnqueueUpdate(UpdateType.Team, firstTeam.Id, _ => firstTeamHasFinished.Task);
            updateQueue.EnqueueUpdate(UpdateType.Team, lastTeam.Id, _ => throw new InvalidOperationException("The last team could not be refreshed"));

            var subject = CreateSubject(inProcessUpdateStatusStore, updateQueue);
            subject.TriggerUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);

            firstTeamHasFinished.SetResult();

            await WaitUntilVerified(() => forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once));
        }

        [Test]
        public void TriggerImmediateUpdate_ShouldForecast_WhenSiblingTeamIsStillWaitingToRefresh()
        {
            var team = new Team { Name = "Sibling Team", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            updateStatusStoreMock
                .Setup(x => x.HasQueuedWork(It.Is<IReadOnlyCollection<UpdateKey>>(keys => keys.Contains(new UpdateKey(UpdateType.Team, team.Id)))))
                .Returns(true);

            var subject = CreateSubject();

            subject.TriggerImmediateUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void TriggerImmediateUpdate_ShouldForecast_WhenAForecastForThePortfolioIsAlreadyOwed()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            Mock.Get(UpdateQueueService)
                .Setup(x => x.IsHeld(new UpdateKey(UpdateType.Forecasts, portfolio.Id)))
                .Returns(true);
            updateStatusStoreMock
                .Setup(x => x.HasQueuedWork(It.Is<IReadOnlyCollection<UpdateKey>>(keys => keys.Contains(new UpdateKey(UpdateType.Forecasts, portfolio.Id)))))
                .Returns(true);

            var subject = CreateSubject();

            subject.TriggerImmediateUpdate(portfolio.Id);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task TriggerImmediateUpdate_ShouldLeaveAWaitingForecastToStillRunExactlyOnce()
        {
            var runningTeam = new Team { Name = "Running Team", Id = 42 };
            var waitingTeam = new Team { Name = "Waiting Team", Id = 43 };
            var portfolio = CreatePortfolio(CreateFeatureWorkedOnBy(runningTeam), CreateFeatureWorkedOnBy(waitingTeam));
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            using var updateQueue = CreateRealUpdateQueue();

            var runningTeamHasFinished = new TaskCompletionSource();
            updateQueue.EnqueueUpdate(UpdateType.Team, runningTeam.Id, _ => runningTeamHasFinished.Task);
            updateQueue.EnqueueUpdate(UpdateType.Team, waitingTeam.Id, _ => Task.CompletedTask);

            var subject = CreateSubject(inProcessUpdateStatusStore, updateQueue);

            subject.TriggerUpdate(portfolio.Id);
            subject.TriggerImmediateUpdate(portfolio.Id);

            runningTeamHasFinished.SetResult();

            await WaitUntilVerified(() => forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Exactly(2)));

            await updateQueue.DrainAsync(CancellationToken.None);

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        }

        // In a bulk refresh the forecast a team hands over can reach the queue before the refresh of its own
        // Portfolio does. That refresh asks for a forecast as soon as it has read the Features, so forecasting
        // first would draw a date the refresh replaces moments later, and announce the Portfolio twice.
        [Test]
        public async Task TriggerUpdate_ShouldForecastOnce_WhenThePortfoliosOwnRefreshJoinsTheQueueBehindTheForecast()
        {
            var team = new Team { Name = "Last Team To Refresh", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            using var updateQueue = CreateRealUpdateQueue();
            var subject = CreateSubject(inProcessUpdateStatusStore, updateQueue);

            var teamIsRefreshing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var teamMayFinish = new TaskCompletionSource();
            updateQueue.EnqueueUpdate(UpdateType.Team, team.Id, async _ =>
            {
                teamIsRefreshing.SetResult();
                await teamMayFinish.Task;
            });
            await teamIsRefreshing.Task.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None);

            subject.TriggerUpdate(portfolio.Id);
            updateQueue.EnqueueUpdate(UpdateType.Features, portfolio.Id, _ =>
            {
                subject.TriggerUpdate(portfolio.Id);
                return Task.CompletedTask;
            });

            teamMayFinish.SetResult();

            await WaitUntilVerified(() => forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce()));
            await WaitUntilNothingIsQueuedOrRunning();

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        // A Portfolio refresh that fails never asks for a forecast, so the forecast that waited for it has to
        // run anyway, or the write the team handed over is lost until the next periodic refresh.
        [Test]
        public async Task TriggerUpdate_ShouldStillForecastOnce_WhenThePortfoliosOwnRefreshItWaitedForFails()
        {
            var team = new Team { Name = "Last Team To Refresh", Id = 42 };
            var portfolio = CreatePortfolioWorkedOnBy(team);
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            using var updateQueue = CreateRealUpdateQueue();
            var subject = CreateSubject(inProcessUpdateStatusStore, updateQueue);

            var teamIsRefreshing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var teamMayFinish = new TaskCompletionSource();
            updateQueue.EnqueueUpdate(UpdateType.Team, team.Id, async _ =>
            {
                teamIsRefreshing.SetResult();
                await teamMayFinish.Task;
            });
            await teamIsRefreshing.Task.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None);

            subject.TriggerUpdate(portfolio.Id);
            updateQueue.EnqueueUpdate(UpdateType.Features, portfolio.Id, _ => throw new InvalidOperationException("The Portfolio could not be refreshed"));

            teamMayFinish.SetResult();

            await WaitUntilVerified(() => forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.AtLeastOnce()));
            await WaitUntilNothingIsQueuedOrRunning();

            forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public void TriggerImmediateUpdate_ShouldForecastAtOnce_WhenThePortfoliosOwnRefreshIsStillQueued_AndLeaveTheNextRequestToWaitForIt()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            updateStatusStoreMock
                .Setup(x => x.HasQueuedWork(It.Is<IReadOnlyCollection<UpdateKey>>(keys => keys.Contains(new UpdateKey(UpdateType.Features, portfolio.Id)))))
                .Returns(true);

            var subject = CreateSubject();

            subject.TriggerImmediateUpdate(portfolio.Id);
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once);
                Mock.Get(UpdateQueueService).Verify(x => x.HoldUntilQueuedWorkClears(
                    new UpdateKey(UpdateType.Forecasts, portfolio.Id),
                    It.Is<IReadOnlyCollection<UpdateKey>>(keys => keys.Contains(new UpdateKey(UpdateType.Features, portfolio.Id))),
                    It.IsAny<Action>()), Times.Once);
            }
        }

        // A forecast asked for by hand has to run at once even when an automatic one for the same Portfolio
        // is queued ahead of it; the automatic one is the request that waits for the Portfolio's own refresh.
        // That refresh is admitted straight into the shared status store, as one queued on another replica
        // would be, so it stays queued while both forecasts run.
        [Test]
        public async Task TriggerImmediateUpdate_ShouldForecastAtOnce_WhileTheAutomaticForecastQueuedAheadOfItWaitsForThePortfoliosOwnRefresh()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            var forecastKey = new UpdateKey(UpdateType.Forecasts, portfolio.Id);
            var portfolioRefresh = new UpdateKey(UpdateType.Features, portfolio.Id);
            inProcessUpdateStatusStore.TryAdmit(portfolioRefresh, new UpdateStatus { UpdateType = UpdateType.Features, Id = portfolio.Id, Status = UpdateProgress.Queued });

            using var updateQueue = CreateRealUpdateQueue();
            var subject = CreateSubject(inProcessUpdateStatusStore, updateQueue);

            bool? automaticForecastWasWaitingWhenTheForecastRan = null;
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()))
                .Callback(() => automaticForecastWasWaitingWhenTheForecastRan = updateQueue.IsHeld(forecastKey))
                .Returns(Task.CompletedTask);

            var otherTeamIsRefreshing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var otherTeamMayFinish = new TaskCompletionSource();
            updateQueue.EnqueueUpdate(UpdateType.Team, TeamOutsideThePortfolioId, async _ =>
            {
                otherTeamIsRefreshing.SetResult();
                await otherTeamMayFinish.Task;
            });
            await otherTeamIsRefreshing.Task.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None);

            subject.TriggerUpdate(portfolio.Id);
            subject.TriggerImmediateUpdate(portfolio.Id);

            otherTeamMayFinish.SetResult();

            await WaitUntilVerified(() => forecastServiceMock.Verify(x => x.UpdateForecastsForPortfolio(portfolio, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Once));
            await WaitUntilVerified(() => domainEventDispatcherMock.Verify(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()), Times.Once));
            await Eventually.Holds(() => updateQueue.IsHeld(forecastKey), "The automatic forecast was never left waiting for the Portfolio's own refresh.");
            await Eventually.Holds(() => automaticForecastWasWaitingWhenTheForecastRan is not null, "The forecasts-updated event was never handled.");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(automaticForecastWasWaitingWhenTheForecastRan, Is.True, "The automatic forecast ran instead of waiting for the Portfolio's own refresh, so the forecast asked for by hand was the one left waiting.");
                Assert.That(inProcessUpdateStatusStore.HasQueuedWork([portfolioRefresh]), Is.True);
            }
        }

        private async Task WaitUntilNothingIsQueuedOrRunning()
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (inProcessUpdateStatusStore.HasActiveWork())
            {
                Assert.That(DateTime.UtcNow, Is.LessThan(deadline), "The update queue never went quiet, so how often the Portfolio was forecast cannot be read yet.");
                await Task.Delay(10, CancellationToken.None);
            }
        }

        [Test]
        public void Update_ShouldRecordASkippedSuccessfulRefreshAndSaySo_WhenTheInputsAreConfirmedUnchanged()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.ConfirmedUnchanged([]));

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Skipped), "A skipped forecast is a successful one, and never a stopped one.");
                Assert.That(ReadUpdateSummary(), Does.Contain(" | forecast=skipped after "));
            }
        }

        [Test]
        public void Update_ShouldStillStageAndAnnounceButRecordNothing_WhenTheInputsAreConfirmedUnchanged()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.ConfirmedUnchanged([]));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            writeBackTriggerServiceMock.Verify(x => x.ResolveForecastWriteBackForPortfolio(TheWriteBackPortfolioOf(portfolio), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()), Times.Once);
            domainEventDispatcherMock.Verify(x => x.PublishAsync(It.Is<PortfolioForecastsUpdated>(e => e.PortfolioId == portfolio.Id), It.IsAny<CancellationToken>()), Times.Once);
            VerifyNoOtherInputRecordingCalls(Times.Once());
        }

        [Test]
        public void Update_ShouldRecordTheInputsLast_AfterStagingAndAnnouncing_WhenTheForecastWasComputed()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));

            var sequence = new List<string>();
            writeBackTriggerServiceMock
                .Setup(x => x.ResolveForecastWriteBackForPortfolio(TheWriteBackPortfolioOf(portfolio), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()))
                .Callback(() => sequence.Add("forecastWriteBack"))
                .Returns(Task.FromResult<IReadOnlyList<WriteBackFieldUpdate>>([]));
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()))
                .Callback(() => sequence.Add("forecastsUpdatedEvent"))
                .Returns(Task.CompletedTask);
            fingerprintStoreMock
                .Setup(x => x.TrySet(UnitId.ForPortfolio(portfolio.Id), TheRunMark, "fresh", It.IsAny<CancellationToken>()))
                .Callback(() => sequence.Add("recordInputs"))
                .ReturnsAsync(true);

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            Assert.That(sequence, Is.EqualTo(WriteBackThenEventDispatchThenRecordOrder));
        }

        [Test]
        public void Update_ShouldLeaveTheMarkAndNotFail_WhenTheComputedForecastHasNoFreshInputs()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, null));

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Succeeded));
                Assert.That(WhatTheRefreshThrew, Is.Null);
            }

            VerifyNoOtherInputRecordingCalls(Times.Once());
        }

        [Test]
        public void Update_ShouldForgetTheInputsAndRecordNothing_WhenTheForecastFails()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("The forecast failed"));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            fingerprintStoreMock.Verify(x => x.Invalidate(It.Is<IReadOnlyCollection<UnitId>>(ids => ids.Count == 1 && ids.Contains(UnitId.ForPortfolio(portfolio.Id))), CancellationToken.None), Times.Once);
            VerifyNoOtherInputRecordingCalls(Times.Never());
        }

        [Test]
        public void Update_ShouldForgetTheInputs_WhenTheForecastIsStopped()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastIsStopped();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            fingerprintStoreMock.Verify(x => x.Invalidate(It.Is<IReadOnlyCollection<UnitId>>(ids => ids.Contains(UnitId.ForPortfolio(portfolio.Id))), CancellationToken.None), Times.Once);
            VerifyNoOtherInputRecordingCalls(Times.Never());
        }

        [Test]
        public void Update_ShouldStillReportTheForecastsOwnFailure_WhenForgettingTheInputsFails()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            var forecastFailure = new InvalidOperationException("The forecast failed");
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(forecastFailure);
            fingerprintStoreMock
                .Setup(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("The database is gone"));

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheRefreshThrew, Is.SameAs(forecastFailure));
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Failed));
            }
        }

        [Test]
        public void Update_ShouldRecordNothingAndSaySo_WhenTheRunCouldNotMarkItself()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(null, "fresh"));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            VerifyNoOtherInputRecordingCalls(Times.Once());
            Assert.That(DebugLines(), Has.Some.Contains(InputsNotRecorded));
        }

        [Test]
        public void Update_ShouldSaySo_WhenTheInputsCouldNotReplaceTheMark()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));
            fingerprintStoreMock
                .Setup(x => x.TrySet(It.IsAny<UnitId>(), It.IsAny<string?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            Assert.That(DebugLines(), Has.Some.Contains(InputsNotRecorded));
        }

        [Test]
        public void Update_ShouldNotSaySo_WhenTheInputsWereRecorded()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            Assert.That(DebugLines(), Has.None.Contains(InputsNotRecorded));
        }

        /// <summary>
        /// The forecasts were saved and the run's mark stands in place of the inputs, so the next round already
        /// cannot match. Nothing has to be forgotten, and the mark must not be swapped for the fresh inputs.
        /// </summary>
        [Test]
        public void Update_ShouldLeaveTheMarkAndForgetNothing_WhenStagingFailsAfterAComputedForecast()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));
            WriteBackCollectorMock
                .Setup(x => x.Stage(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<WriteBackFieldUpdate>>()))
                .Throws(new InvalidOperationException("Staging failed"));

            var recorded = CaptureTheFinishedRound();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Failed));
            VerifyNoOtherInputRecordingCalls(Times.Never());
        }

        [Test]
        public void Update_ShouldLeaveTheMarkAndForgetNothing_WhenAnnouncingFailsAfterAComputedForecast()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("Publishing failed"));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            VerifyNoOtherInputRecordingCalls(Times.Never());
        }

        /// <summary>
        /// A skipped run writes no mark, so the inputs it confirmed would still match next round. A failure part
        /// way through it is a reason to doubt them, and doubt means compute.
        /// </summary>
        [Test]
        public void Update_ShouldForgetTheInputs_WhenStagingFailsAfterASkippedForecast()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.ConfirmedUnchanged([]));
            WriteBackCollectorMock
                .Setup(x => x.Stage(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<WriteBackFieldUpdate>>()))
                .Throws(new InvalidOperationException("Staging failed"));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            fingerprintStoreMock.Verify(x => x.Invalidate(It.Is<IReadOnlyCollection<UnitId>>(ids => ids.Count == 1 && ids.Contains(UnitId.ForPortfolio(portfolio.Id))), CancellationToken.None), Times.Once);
            VerifyNoOtherInputRecordingCalls(Times.Never());
        }

        [Test]
        public void Update_ShouldTimeTheGatherTheSimulationTheSaveAndThePublishingApart_AtDebug()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            Assert.That(DebugLines().Where(line => line.StartsWith("Forecast round timings", StringComparison.Ordinal)), Has.Exactly(1).Match(
                $@"^Forecast round timings \| Portfolio '{portfolio.Name}' \| gather=\d+ms \| simulate=\d+ms \| save=\d+ms \| publish=\d+ms$"));
        }

        /// <summary>
        /// Confirming the stored forecasts is the only write of a quiet round, so it has to land inside the
        /// save figure rather than between the figures, where nothing would show it.
        /// </summary>
        [Test]
        public void Update_ShouldCountTheConfirmationInTheSaveFigure_WhenTheInputsAreConfirmedUnchanged()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.ConfirmedUnchanged(TheFeaturesTheSkippedForecastRead));
            itemForecastStoreMock
                .Setup(x => x.ConfirmForecastsAsOf(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Returns(async () => await Task.Delay(SlowForecastMilliseconds, CancellationToken.None));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            var timings = DebugLines().Single(line => line.StartsWith("Forecast round timings", StringComparison.Ordinal));
            var saveMs = int.Parse(timings.Split("save=")[1].Split("ms")[0], System.Globalization.CultureInfo.InvariantCulture);

            Assert.That(saveMs, Is.GreaterThanOrEqualTo(ShortestCredibleDurationMilliseconds));
        }

        private List<string> DebugLines()
        {
            return [.. loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Debug)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty)];
        }

        [Test]
        public void Update_ShouldConfirmTheForecastsOfEveryFeatureItRead_AtTheRound_BeforeStagingAndAnnouncing_WhenTheInputsAreConfirmedUnchanged()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.ConfirmedUnchanged(TheFeaturesTheSkippedForecastRead));

            var sequence = new List<string>();
            IReadOnlyCollection<int>? confirmedFeatures = null;
            var confirmedAt = DateTime.MinValue;
            itemForecastStoreMock
                .Setup(x => x.ConfirmForecastsAsOf(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Callback<IReadOnlyCollection<int>, DateTime, CancellationToken>((ids, at, _) =>
                {
                    sequence.Add("confirmForecasts");
                    confirmedFeatures = ids;
                    confirmedAt = at;
                })
                .Returns(Task.CompletedTask);
            writeBackTriggerServiceMock
                .Setup(x => x.ResolveForecastWriteBackForPortfolio(TheWriteBackPortfolioOf(portfolio), It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<Feature>>()))
                .Callback(() => sequence.Add("forecastWriteBack"))
                .Returns(Task.FromResult<IReadOnlyList<WriteBackFieldUpdate>>([]));
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<PortfolioForecastsUpdated>(), It.IsAny<CancellationToken>()))
                .Callback(() => sequence.Add("forecastsUpdatedEvent"))
                .Returns(Task.CompletedTask);

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(confirmedFeatures, Is.EquivalentTo(TheFeaturesTheSkippedForecastRead));
                Assert.That(confirmedAt, Is.EqualTo(Now));
                Assert.That(sequence, Is.EqualTo(ConfirmThenWriteBackThenEventDispatchOrder));
            }
        }

        [Test]
        public void Update_ShouldConfirmNothing_WhenTheForecastWasComputed()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastAnswers(new ForecastRunOutcome.Computed(TheRunMark, "fresh"));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            VerifyNothingWasConfirmed();
        }

        [Test]
        public void Update_ShouldConfirmNothing_WhenTheForecastFails()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("The simulation failed"));

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            VerifyNothingWasConfirmed();
        }

        [Test]
        public void Update_ShouldConfirmNothing_WhenTheForecastIsStopped()
        {
            var portfolio = CreatePortfolio();
            forecastInputsMock.Setup(x => x.OneWithoutForecasts(portfolio.Id)).Returns(portfolio);
            TheForecastIsStopped();

            var subject = CreateSubject();
            subject.TriggerUpdate(portfolio.Id);

            VerifyNothingWasConfirmed();
        }

        /// <summary>Reading the Portfolio and its Teams is how a round starts; what these tests pin is that it records or forgets nothing beyond what they verified.</summary>
        private void VerifyNoOtherInputRecordingCalls(Times featureCountReads)
        {
            forecastInputsMock.Verify(x => x.OneWithoutForecasts(It.IsAny<int>()), Times.AtMost(int.MaxValue));
            forecastInputsMock.Verify(x => x.FeatureCountOf(It.IsAny<int>()), featureCountReads);
            forecastInputsMock.VerifyNoOtherCalls();
            fingerprintStoreMock.VerifyNoOtherCalls();
        }

        /// <summary>Staging a forecast write-back reads the Portfolio's Features; confirming a forecast is the only other thing a round does to them.</summary>
        private void VerifyNothingWasConfirmed()
        {
            featureRepositoryMock.Verify(x => x.FeaturesOfUpperUnit(It.IsAny<int>()), Times.AtMost(int.MaxValue));
            featureRepositoryMock.VerifyNoOtherCalls();
            itemForecastStoreMock.VerifyNoOtherCalls();
        }

        private void VerifyTheRoundSurvivedAWriteBackThatCouldNotBeRead(Portfolio portfolio, RecordedFinishedRound recorded)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(WhatTheRefreshThrew, Is.Null);
                Assert.That(recorded.Round.Outcome, Is.EqualTo(ForecastRoundFinished.RoundOutcome.Succeeded));
                domainEventDispatcherMock.Verify(x => x.PublishAsync(It.Is<PortfolioForecastsUpdated>(e => e.PortfolioId == portfolio.Id), It.IsAny<CancellationToken>()), Times.Once);
                fingerprintStoreMock.Verify(x => x.TrySet(UnitId.ForPortfolio(portfolio.Id), TheRunMark, "fresh", It.IsAny<CancellationToken>()), Times.Once);
                fingerprintStoreMock.Verify(x => x.Invalidate(It.IsAny<IReadOnlyCollection<UnitId>>(), It.IsAny<CancellationToken>()), Times.Never);
                WriteBackCollectorMock.Verify(x => x.Stage(It.IsAny<WorkTrackingSystemConnection>(), It.IsAny<IReadOnlyList<WriteBackFieldUpdate>>()), Times.Never);
            }
        }

        private void TheForecastAnswers(ForecastRunOutcome outcome)
        {
            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(outcome);
        }

        private void RecordUpdate(UpdateType updateType, int id, UpdateProgress progress)
        {
            inProcessUpdateStatusStore.TryAdmit(
                new UpdateKey(updateType, id),
                new UpdateStatus { UpdateType = updateType, Id = id, Status = progress });
        }

        private void TheForecastIsStopped()
        {
            var stopped = new CancellationToken(canceled: true);
            cancellationContext.Current = stopped;

            forecastServiceMock
                .Setup(x => x.UpdateForecastsForPortfolio(It.IsAny<Portfolio>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new OperationCanceledException(stopped));
        }

        private string ReadUpdateSummary()
        {
            var summary = loggerMock.Invocations
                .Where(i => i.Arguments[0] is LogLevel.Information)
                .Select(i => i.Arguments[2]?.ToString() ?? string.Empty)
                .SingleOrDefault(message => message.Contains("Update completed", StringComparison.Ordinal));

            Assert.That(summary, Is.Not.Null, "The forecast wrote no summary line.");

            return summary!;
        }

        private RecordedFinishedRound CaptureTheFinishedRound()
        {
            var recorded = new RecordedFinishedRound();
            domainEventDispatcherMock
                .Setup(x => x.PublishAsync(It.IsAny<ForecastRoundFinished>(), It.IsAny<CancellationToken>()))
                .Callback<ForecastRoundFinished, CancellationToken>((finished, _) => recorded.Record(finished))
                .Returns(Task.CompletedTask);

            return recorded;
        }

        private sealed class RecordedFinishedRound
        {
            private ForecastRoundFinished? round;

            public ForecastRoundFinished Round => round ?? throw new AssertionException("The forecast round did not announce that it finished.");

            public void Record(ForecastRoundFinished finished)
            {
                round = finished;
            }
        }

        private ForecastUpdater CreateSubject()
        {
            return CreateSubject(updateStatusStoreMock.Object);
        }

        private ForecastUpdater CreateSubject(IUpdateStatusStore statusStore)
        {
            return CreateSubject(statusStore, UpdateQueueService);
        }

        private ForecastUpdater CreateSubject(IUpdateStatusStore statusStore, IUpdateQueueService updateQueueService)
        {
            return new ForecastUpdater(loggerMock.Object, ServiceScopeFactory, updateQueueService, domainEventDispatcherMock.Object, statusStore, cancellationContext, Time);
        }

        private UpdateQueueService CreateRealUpdateQueue()
        {
            var hubContextMock = new Mock<IHubContext<UpdateNotificationHub>>();
            hubContextMock.Setup(hub => hub.Clients.Group(It.IsAny<string>())).Returns(Mock.Of<IClientProxy>());

            return new UpdateQueueService(
                Mock.Of<ILogger<UpdateQueueService>>(),
                hubContextMock.Object,
                new UpdateSubstrate(inProcessUpdateStatusStore, new InProcessUpdateExecutionLock(), new InProcessUpdateCompletionNotifier(), new InProcessUpdateCancellationNotifier()),
                ServiceScopeFactory,
                new DatabaseMaintenanceGate(inProcessUpdateStatusStore),
                new WriteBackRoundContext(),
                new UpdateCancellationContext());
        }

        private Portfolio CreatePortfolioWorkedOnBy(Team team)
        {
            return CreatePortfolio(CreateFeatureWorkedOnBy(team));
        }

        private Feature CreateFeatureWorkedOnBy(Team team)
        {
            var feature = new Feature { Name = "Feature", Id = idCounter++ };
            feature.FeatureWork.Add(new FeatureWork(team, 3, 5, feature));

            return feature;
        }

        private Portfolio CreatePortfolio(params Feature[] features)
        {
            var portfolio = CreatePortfolio(Now, features);

            return portfolio;
        }

        private Portfolio CreatePortfolio(DateTime lastUpdatedTime, params Feature[] features)
        {
            var portfolio = new Portfolio
            {
                Name = "Project",
                Id = idCounter++,
                UpdateTime = lastUpdatedTime,
                StoredOn = new WorkTrackingSystemConnection { Id = TheConnectionId },
                WorkTrackingSystemConnectionId = TheConnectionId,
            };
            foreach (var held in features)
            {
                Hold(portfolio, held);
            }
            return portfolio;
        }

        private const int TheConnectionId = 77;

        private static WorkTrackingSystemConnection ConnectionMappingAForecast()
        {
            var connection = new WorkTrackingSystemConnection { Id = TheConnectionId };
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                ValueSource = WriteBackValueSource.ForecastPercentile85,
                AppliesTo = WriteBackAppliesTo.Portfolio,
            });

            return connection;
        }

        private static WorkTrackingSystemConnection ConnectionMappingNoForecast()
        {
            var connection = new WorkTrackingSystemConnection { Id = TheConnectionId };
            connection.WriteBackMappingDefinitions.Add(new WriteBackMappingDefinition
            {
                ValueSource = WriteBackValueSource.FeatureSize,
                AppliesTo = WriteBackAppliesTo.Portfolio,
            });

            return connection;
        }

        private static Portfolio TheWriteBackPortfolioOf(Portfolio portfolio) => It.Is<Portfolio>(candidate => candidate.Id == portfolio.Id);
    }
}
