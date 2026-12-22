using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;
using NUnit.Framework;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// Whether a refresh downloads the whole query or only what moved, and whether it names a reason, for a
    /// Team and for a Portfolio. Every row starts from records the tracker has stamped and has not changed
    /// since, so the stored fingerprint is the only thing that can make the refresh download everything.
    /// </summary>
    public class RefreshFetchDecisionTest
    {
        private static readonly string[] TheStoredRecords = ["ITEM-1", "ITEM-2", "ITEM-3"];
        private static readonly DateTime TheDayEverythingWasLastRead = new(2026, 9, 1, 9, 0, 0, DateTimeKind.Utc);

        private Mock<IWorkTrackingConnector> connector;
        private Mock<IIncrementalSource> scanner;
        private Mock<IFeatureSource> featureSource;
        private Mock<IWorkItemRepository> workItemRepository;
        private Mock<IFeatureRepository> featureRepository;
        private List<WorkItem> storedWorkItems;
        private int nextId;

        private FetchStatesHeldInMemory fetchStates = new();

        [SetUp]
        public void SetUp()
        {
            fetchStates = new FetchStatesHeldInMemory();
            connector = new Mock<IWorkTrackingConnector>();
            scanner = connector.As<IIncrementalSource>();
            featureSource = connector.As<IFeatureSource>();
            workItemRepository = new Mock<IWorkItemRepository>();
            featureRepository = new Mock<IFeatureRepository>();
            storedWorkItems = [];
            nextId = 1;

            scanner.Setup(source => source.SupportsIncrementalSync(It.IsAny<WorkTrackingSystemConnection>())).Returns(true);
            workItemRepository.Setup(repository => repository.ItemsOfTeam(It.IsAny<int>()))
                .Returns((int teamId) => storedWorkItems.Where(item => item.TeamId == teamId).ToList());
            workItemRepository.Setup(repository => repository.ItemsWithParent(It.IsAny<string>()))
                .Returns((string parentReferenceId) => storedWorkItems.Where(item => item.ParentReferenceId == parentReferenceId).ToList());
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_TheQueryWasEditedSinceTheLastRefresh_DownloadsTheWholeQueryAndSaysAConfigurationChangeIsWhy()
        {
            var team = ATeamWhoseRecordsHaveNotMovedSinceItWasLastRefreshed();
            var fingerprintOfTheLastRefresh = fetchStates.Of(team);
            team.DataRetrievalValue = "project = SOMETHING-ELSE";

            var outcome = await TheBuilder().BuildTeamRefresh().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full), "An edited query has to download the whole query: a delta would skip records the new query now returns.");
                Assert.That(outcome.RecordsFetched, Is.EqualTo(TheStoredRecords.Length));
                Assert.That(outcome.Reason, Is.EqualTo("configuration-changed"), "The operator has to be told that their edit is why everything was downloaded.");
                Assert.That(fetchStates.Of(team), Is.EqualTo(FetchFingerprint.For(team.OnItsConnection())), "The refresh has to remember what it asked for, or the next one downloads everything again.");
                Assert.That(fetchStates.Of(team), Is.Not.EqualTo(fingerprintOfTheLastRefresh));
            }

            scanner.Verify(source => source.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
            connector.Verify(source => source.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_NoFingerprintWasEverStored_DownloadsTheWholeQueryWithoutNamingAReason()
        {
            var team = ATeamWhoseRecordsHaveNotMovedSinceItWasLastRefreshed();
            fetchStates.Hold(team, null);

            var outcome = await TheBuilder().BuildTeamRefresh().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full), "An instance that upgraded into this release has no fingerprint, and has to download everything once.");
                Assert.That(outcome.RecordsFetched, Is.EqualTo(TheStoredRecords.Length));
                Assert.That(outcome.Reason, Is.Null, "Nobody changed anything, so no configuration change may be named as the reason.");
                Assert.That(fetchStates.Of(team), Is.EqualTo(FetchFingerprint.For(team.OnItsConnection())), "The refresh has to remember what it asked for, or the next one downloads everything again.");
            }

            scanner.Verify(source => source.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
            connector.Verify(source => source.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_TheDownloadAfterAnEditFailed_TheNextRefreshDownloadsTheWholeQueryAgain()
        {
            var team = ATeamWhoseRecordsHaveNotMovedSinceItWasLastRefreshed();
            team.DataRetrievalValue = "project = SOMETHING-ELSE";
            connector.SetupSequence(source => source.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("The tracker did not answer."))
                .ReturnsAsync([]);
            Assert.That(async () => await TheBuilder().BuildTeamRefresh().UpdateWorkItemsForTeam(team.OnItsConnection()), Throws.InstanceOf<HttpRequestException>());

            var outcome = await TheBuilder().BuildTeamRefresh().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full), "The edit was never downloaded, so a delta would skip records the new query returns.");
                Assert.That(outcome.Reason, Is.EqualTo("configuration-changed"));
            }
        }

        [Test]
        public async Task UpdateWorkItemsForTeam_NothingWasEditedSinceTheLastRefresh_DownloadsOnlyWhatMovedAndNamesNoReason()
        {
            var team = ATeamWhoseRecordsHaveNotMovedSinceItWasLastRefreshed();
            var fingerprintOfTheLastRefresh = fetchStates.Of(team);

            var outcome = await TheBuilder().BuildTeamRefresh().UpdateWorkItemsForTeam(team.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Delta), "Nothing the query asks for changed, so the cheap refresh is the right one.");
                Assert.That(outcome.RecordsScanned, Is.EqualTo(TheStoredRecords.Length));
                Assert.That(outcome.RecordsFetched, Is.Zero, "No record moved, so none is downloaded.");
                Assert.That(outcome.Reason, Is.Null);
                Assert.That(fetchStates.Of(team), Is.EqualTo(fingerprintOfTheLastRefresh));
            }

            connector.Verify(source => source.GetWorkItemsForTeam(It.IsAny<TeamOnItsConnection>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_TheQueryWasEditedSinceTheLastRefresh_DownloadsEveryFeatureAndSaysAConfigurationChangeIsWhy()
        {
            var portfolio = APortfolioWhoseFeaturesHaveNotMovedSinceItWasLastRefreshed();
            var fingerprintOfTheLastRefresh = fetchStates.Of(portfolio);
            portfolio.DataRetrievalValue = "project = SOMETHING-ELSE";

            var outcome = await TheBuilder().BuildPortfolioRefresh().UpdateFeaturesForPortfolio(portfolio.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full), "An edited query has to download every Feature: a delta would skip Features the new query now returns.");
                Assert.That(outcome.RecordsFetched, Is.EqualTo(TheStoredRecords.Length));
                Assert.That(outcome.Reason, Is.EqualTo("configuration-changed"), "The operator has to be told that their edit is why everything was downloaded.");
                Assert.That(fetchStates.Of(portfolio), Is.EqualTo(FetchFingerprint.For(portfolio.OnItsConnection())), "The refresh has to remember what it asked for, or the next one downloads everything again.");
                Assert.That(fetchStates.Of(portfolio), Is.Not.EqualTo(fingerprintOfTheLastRefresh));
            }

            scanner.Verify(source => source.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
            featureSource.Verify(source => source.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_NoFingerprintWasEverStored_DownloadsEveryFeatureWithoutNamingAReason()
        {
            var portfolio = APortfolioWhoseFeaturesHaveNotMovedSinceItWasLastRefreshed();
            fetchStates.Hold(portfolio, null);

            var outcome = await TheBuilder().BuildPortfolioRefresh().UpdateFeaturesForPortfolio(portfolio.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Full), "An instance that upgraded into this release has no fingerprint, and has to download everything once.");
                Assert.That(outcome.RecordsFetched, Is.EqualTo(TheStoredRecords.Length));
                Assert.That(outcome.Reason, Is.Null, "Nobody changed anything, so no configuration change may be named as the reason.");
                Assert.That(fetchStates.Of(portfolio), Is.EqualTo(FetchFingerprint.For(portfolio.OnItsConnection())), "The refresh has to remember what it asked for, or the next one downloads everything again.");
            }

            scanner.Verify(source => source.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>()), Times.Never);
            featureSource.Verify(source => source.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task UpdateFeaturesForPortfolio_NothingWasEditedSinceTheLastRefresh_DownloadsOnlyWhatMovedAndNamesNoReason()
        {
            var portfolio = APortfolioWhoseFeaturesHaveNotMovedSinceItWasLastRefreshed();
            var fingerprintOfTheLastRefresh = fetchStates.Of(portfolio);

            var outcome = await TheBuilder().BuildPortfolioRefresh().UpdateFeaturesForPortfolio(portfolio.OnItsConnection());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Mode, Is.EqualTo(SyncMode.Delta), "Nothing the query asks for changed, so the cheap refresh is the right one.");
                Assert.That(outcome.RecordsScanned, Is.EqualTo(TheStoredRecords.Length));
                Assert.That(outcome.RecordsFetched, Is.Zero, "No Feature moved, so none is downloaded.");
                Assert.That(outcome.Reason, Is.Null);
                Assert.That(fetchStates.Of(portfolio), Is.EqualTo(fingerprintOfTheLastRefresh));
            }

            featureSource.Verify(source => source.GetFeaturesForPortfolio(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        private Team ATeamWhoseRecordsHaveNotMovedSinceItWasLastRefreshed()
        {
            var team = new Team { Id = nextId++, Name = "Team" };
            team.WorkItemTypes.Add("User Story");
            team.StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
            fetchStates.Hold(team, FetchFingerprint.For(team.OnItsConnection()));

            foreach (var referenceId in TheStoredRecords)
            {
                storedWorkItems.Add(new WorkItem
                {
                    Id = nextId++,
                    ReferenceId = referenceId,
                    State = "To Do",
                    StateCategory = StateCategories.ToDo,
                    Team = team,
                    TeamId = team.Id,
                    LastChangedRemote = TheDayEverythingWasLastRead,
                });
            }

            scanner.Setup(source => source.SweepWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. TheStoredRecords.Select(referenceId => new RemoteRecordStamp(referenceId, TheDayEverythingWasLastRead))]);
            connector.Setup(source => source.GetWorkItemsForTeam(team.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. TheStoredRecords.Select(referenceId => new WorkItem
                {
                    ReferenceId = referenceId,
                    State = "To Do",
                    StateCategory = StateCategories.ToDo,
                    LastChangedRemote = TheDayEverythingWasLastRead,
                })]);

            return team;
        }

        private Portfolio APortfolioWhoseFeaturesHaveNotMovedSinceItWasLastRefreshed()
        {
            var portfolio = new Portfolio { Id = nextId++, Name = "Release 1", InfersDefaultFeatureSize = true };
            portfolio.WorkItemTypes.Add("Feature");
            portfolio.StoredOn = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.Jira };
            portfolio.UpdateTime = TheDayEverythingWasLastRead;
            fetchStates.Hold(portfolio, FetchFingerprint.For(portfolio.OnItsConnection()));
            Feature[] heldFeatures = [.. TheStoredRecords.Select(AFeature)];
            foreach (var held in heldFeatures)
            {
                held.IsHeldBy(portfolio);
            }
            featureRepository.Setup(repository => repository.EveryFeatureOfPortfolio(portfolio.Id)).Returns(() => [.. heldFeatures]);
            featureRepository.Setup(repository => repository.EveryFeatureClaimedBy(portfolio.Id)).Returns(() => [.. heldFeatures]);

            scanner.Setup(source => source.SweepFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. TheStoredRecords.Select(referenceId => new RemoteRecordStamp(referenceId, TheDayEverythingWasLastRead))]);
            featureSource.Setup(source => source.GetFeaturesForPortfolio(portfolio.OnItsConnection(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([.. TheStoredRecords.Select(AFeature)]);
            scanner.Setup(source => source.SweepParentFeatures(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);
            featureSource.Setup(source => source.GetParentFeaturesDetails(It.IsAny<PortfolioOnItsConnection>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync([]);

            return portfolio;
        }

        private Feature AFeature(string referenceId)
            => new() { Id = nextId++, ReferenceId = referenceId, LastChangedRemote = TheDayEverythingWasLastRead };

        private WorkItemRefreshTestBuilder TheBuilder()
            => new WorkItemRefreshTestBuilder()
                .WithFetchStates(fetchStates)
                .WithConnector(connector.Object)
                .WithWorkItemRepository(workItemRepository.Object)
                .WithFeatureRepository(featureRepository.Object);
    }
}
