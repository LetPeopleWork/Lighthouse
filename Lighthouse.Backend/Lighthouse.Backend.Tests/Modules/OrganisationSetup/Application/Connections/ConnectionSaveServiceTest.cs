using System.Globalization;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Connections
{
    public class ConnectionSaveServiceTest
    {
        private const int OwnedConnectionId = 12;

        private const int OtherConnectionId = 99;

        private const int CausedById = 40;

        private const int ParentLinkId = 41;

        private const int TheListedField = 42;

        private static readonly int[] TeamsOnTheOwnedConnection = [2];

        private static readonly int[] PortfoliosOnTheOwnedConnection = [7];

        private static readonly int[] TheTwoFollowingTeams = [2, 5];

        private static readonly string[] TokenThenSave = ["token", "save"];

        private static readonly string[] TeamsOwningCausedByInCreationOrder = ["Yankee", "Zulu"];

        private static readonly string[] EachDefaultWithTheUpdatesQueuedForItsOwnGrain =
        [
            "Connection Connection changed the Teams' Parent sources default from none to Caused by; 2 Teams follow it: Alpha, Bravo; 2 updates queued; parent sources moved 2 Teams.",
            "Connection Connection changed the Portfolios' Parent sources default from none to Caused by; 1 Portfolio follows it: Card Issuing; 1 update queued; parent sources moved 1 Portfolio.",
        ];

        private static readonly string[] UpdateAfterTheFieldIsStored = ["update-with-field"];

        private static readonly string[] PortfoliosOwningCausedByInCreationOrder = ["Parent Override", "Dependency", "Size", "Feature Owner", "Estimation"];

        private Mock<IConnectionReader> connectionReaderMock;
        private Mock<IConnectionStore> connectionStoreMock;
        private Mock<TeamRepository> teamRepositoryMock;
        private Mock<PortfolioRepository> portfolioRepositoryMock;
        private Mock<IDomainEventDispatcher> domainEventDispatcherMock;
        private Mock<ILogger<ConnectionSaveService>> loggerMock;
        private Mock<ITerminologyService> terminologyServiceMock;
        private Mock<IPredefinedAdditionalFields> predefinedFieldsMock;

        [SetUp]
        public void Setup()
        {
            connectionReaderMock = new Mock<IConnectionReader>();
            connectionStoreMock = new Mock<IConnectionStore>();
            teamRepositoryMock = UnitRepositoryDoubles.Teams();
            portfolioRepositoryMock = UnitRepositoryDoubles.Portfolios();
            domainEventDispatcherMock = new Mock<IDomainEventDispatcher>();
            loggerMock = new Mock<ILogger<ConnectionSaveService>>();
            terminologyServiceMock = new Mock<ITerminologyService>();
            predefinedFieldsMock = new Mock<IPredefinedAdditionalFields>();
            predefinedFieldsMock.Setup(x => x.For(It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
        }

        [Test]
        public async Task Open_AConnectionThatDoesNotExist_OpensNoSave()
        {
            var subject = CreateSubject();

            var handle = await subject.Open(OwnedConnectionId, CancellationToken.None);

            Assert.That(handle, Is.Null);
        }

        [Test]
        public async Task Saving_AJiraConnectionWithoutItsPredefinedField_StoresItBeforeTheUpdate()
        {
            var calls = new List<string>();
            var connection = GivenTheOwnedConnection();
            connection.WorkTrackingSystem = WorkTrackingSystems.Jira;
            predefinedFieldsMock.Setup(x => x.For(connection))
                .Returns([new AdditionalFieldDefinition { DisplayName = "Flagged", Reference = "customfield_1", IsPredefined = true }]);
            connectionStoreMock.Setup(x => x.Update(connection)).Callback(() => calls.Add(connection.AdditionalFieldDefinitions.Count == 1 ? "update-with-field" : "update-without-field"));
            teamRepositoryMock.AnswersUnitReadsFrom(() => new List<Team>());
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio>());
            var subject = CreateSubject();
            var handle = await OpenTheOwnedConnection(subject);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(calls, Is.EqualTo(UpdateAfterTheFieldIsStored));
        }

        [Test]
        public async Task Saving_APredefinedFieldWithADriftedReference_CorrectsItInPlaceKeepingItsId()
        {
            var connection = GivenTheOwnedConnection();
            connection.WorkTrackingSystem = WorkTrackingSystems.Jira;
            var stored = new AdditionalFieldDefinition { Id = 9, DisplayName = "Flagged", Reference = "stale", IsPredefined = true };
            connection.AdditionalFieldDefinitions.Add(stored);
            predefinedFieldsMock.Setup(x => x.For(connection))
                .Returns([new AdditionalFieldDefinition { DisplayName = "Flagged", Reference = "customfield_1", IsPredefined = true }]);
            teamRepositoryMock.AnswersUnitReadsFrom(() => new List<Team>());
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio>());
            var subject = CreateSubject();
            var handle = await OpenTheOwnedConnection(subject);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(connection.AdditionalFieldDefinitions.Single(), Is.SameAs(stored));
                Assert.That(stored.Id, Is.EqualTo(9));
                Assert.That(stored.Reference, Is.EqualTo("customfield_1"));
            }
        }

        [Test]
        public async Task Commit_WithTheClientsConcurrencyToken_AppliesItBeforeSaving()
        {
            var token = Guid.NewGuid();
            var calls = new List<string>();
            connectionStoreMock.Setup(x => x.ApplyConcurrencyTokenForEdit(It.IsAny<IConcurrencyTokenEntity>(), token))
                .Callback(() => calls.Add("token"));
            connectionStoreMock.Setup(x => x.SaveChanges()).Callback(() => calls.Add("save")).Returns(Task.CompletedTask);
            var subject = CreateSubjectForAConnectionWithOwnersHereAndElsewhere();
            var handle = await OpenTheOwnedConnection(subject);

            var outcome = await subject.Commit(handle, token, startUpdates: true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Refused, Is.False);
                Assert.That(calls, Is.EqualTo(TokenThenSave));
            }

            connectionStoreMock.Verify(x => x.Update(handle.Connection), Times.Once);
            connectionStoreMock.Verify(x => x.ApplyConcurrencyTokenForEdit(handle.Connection, token), Times.Once);
        }

        [Test]
        public async Task Commit_WithoutAConcurrencyToken_SavesWithoutApplyingOne()
        {
            var subject = CreateSubjectForAConnectionWithOwnersHereAndElsewhere();
            var handle = await OpenTheOwnedConnection(subject);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
            connectionStoreMock.Verify(x => x.ApplyConcurrencyTokenForEdit(It.IsAny<IConcurrencyTokenEntity>(), It.IsAny<Guid>()), Times.Never);
        }

        [Test]
        public async Task Commit_FieldAdded_PublishesTheTeamsAndPortfoliosOnThisConnectionOnly()
        {
            var subject = CreateSubjectForAConnectionWithOwnersHereAndElsewhere();
            ConnectionFetchShapeChanged? published = null;
            domainEventDispatcherMock.Setup(x => x.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()))
                .Callback<ConnectionFetchShapeChanged, CancellationToken>((change, _) => published = change)
                .Returns(Task.CompletedTask);
            var handle = await OpenTheOwnedConnection(subject);
            AddAField(handle);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(published?.ConnectionId, Is.EqualTo(OwnedConnectionId));
                Assert.That(published?.TeamIds, Is.EqualTo(TeamsOnTheOwnedConnection));
                Assert.That(published?.PortfolioIds, Is.EqualTo(PortfoliosOnTheOwnedConnection));
            }
        }

        [Test]
        public async Task Commit_FieldAddedButUpdatesLeftForLater_PublishesNothing()
        {
            var subject = CreateSubjectForAConnectionWithOwnersHereAndElsewhere();
            var handle = await OpenTheOwnedConnection(subject);
            AddAField(handle);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
            VerifyNothingWasPublished();
        }

        [Test]
        public async Task Commit_OnlyTheNameChanged_PublishesNothing()
        {
            var subject = CreateSubjectForAConnectionWithOwnersHereAndElsewhere();
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.Name = "Renamed";

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
            VerifyNothingWasPublished();
        }

        [Test]
        public async Task Commit_FieldAddedToAConnectionNoTeamOrPortfolioUses_PublishesNothing()
        {
            GivenTheOwnedConnection();
            teamRepositoryMock.AnswersUnitReadsFrom(() => new List<Team>());
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio>());
            var subject = CreateSubject();
            var handle = await OpenTheOwnedConnection(subject);
            AddAField(handle);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
            VerifyNothingWasPublished();
        }

        [TestCase(FailingStep.LookingUpTheTeamsAndPortfolios)]
        [TestCase(FailingStep.PublishingTheChange)]
        public async Task Commit_StartingUpdatesFailsAfterAStoredSave_ReportsSavedAndLogsOneError(FailingStep failingStep)
        {
            var connection = GivenTheOwnedConnection();
            var failure = new InvalidOperationException("the database went away");
            if (failingStep == FailingStep.LookingUpTheTeamsAndPortfolios)
            {
                teamRepositoryMock.SetupSequence(x => x.StoredOnConnection(It.IsAny<int>()))
                    .Returns(new List<Team>())
                    .Throws(failure);
            }
            else
            {
                teamRepositoryMock.AnswersUnitReadsFrom(() => new List<Team> { new() { Id = 2, WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection } });
                portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio>());
                domainEventDispatcherMock.Setup(x => x.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()))
                    .ThrowsAsync(failure);
            }

            var subject = CreateSubject();
            var handle = await OpenTheOwnedConnection(subject);
            AddAField(handle);

            var outcome = await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(outcome.Refused, Is.False);
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
            loggerMock.Verify(
                x => x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(OwnedConnectionId.ToString(CultureInfo.InvariantCulture))),
                    failure,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        public enum FailingStep
        {
            LookingUpTheTeamsAndPortfolios,
            PublishingTheChange,
        }

        [Test]
        public async Task Commit_TheTeamsDefaultChanged_LogsOneEntryNamingTheFollowersInTheOrderTheyWereCreated()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            var written = log.Written(LogLevel.Information);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(written, Has.Count.EqualTo(1));
                Assert.That(written, Has.Some.EqualTo("Connection Connection changed the Teams' Parent sources default from none to Caused by; 2 Teams follow it: Alpha, Bravo; no update queued; parent sources moved 2 Teams."));
            }
        }

        [Test]
        public async Task Commit_AParentSourcesDefaultOfSeveralSources_IsLoggedAsTheListItIs()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.SetParentSourcesDefaultForTeams(ParentSources.Of(
                [ParentSourceEntry.Field(CausedById), ParentSourceEntry.TrackerParent, ParentSourceEntry.Field(TheListedField)]).List);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information).Single(), Does.Contain($"from none to Caused by, own Parent, Unknown field (id {TheListedField});"));
        }

        [Test]
        public async Task Commit_AParentSourcesDefaultOfAFieldThenTheOwnParent_IsLoggedByThatFieldAlone()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.SetParentSourcesDefaultForTeams(ParentSources.FromTheLegacyField(CausedById));

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information).Single(), Does.Contain("from none to Caused by;"));
        }

        [Test]
        public async Task Commit_AParentSourcesDefaultOfTheOwnParentThenAField_NamesBoth()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.SetParentSourcesDefaultForTeams(ParentSources.Of([ParentSourceEntry.TrackerParent, ParentSourceEntry.Field(CausedById)]).List);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information).Single(), Does.Contain("from none to own Parent, Caused by;"));
        }

        [Test]
        public async Task Commit_TheTeamsDefaultUnchanged_LogsNothing()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.Name = "Renamed";

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Everything, Is.Empty);
        }

        [Test]
        public async Task Commit_TheTeamsDefaultSetButEveryTeamOwnsItsField_LogsOneEntrySayingNoTeamFollowsIt()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log, [new Team { Id = 2, Name = "Alpha", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentOverride(CausedById)]);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Parent sources default from none to Caused by; no Team follows it; no update queued; parent sources moved no Team."));
        }

        [Test]
        public async Task Commit_TheTeamsDefaultSetAndOneTeamFollowsIt_LogsOneEntrySayingTheTeamFollowsIt()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log, [new Team { Id = 2, Name = "Alpha", WorkTrackingSystemConnectionId = OwnedConnectionId }]);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Parent sources default from none to Caused by; 1 Team follows it: Alpha; no update queued; parent sources moved 1 Team."));
        }

        [Test]
        public async Task Commit_TheTeamsDefaultCleared_LogsOneEntryNamingTheFieldItWas()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log, defaultBeforeSave: CausedById);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = null;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Parent sources default from Caused by to none; 2 Teams follow it: Alpha, Bravo; no update queued; parent sources moved 2 Teams."));
        }

        [Test]
        public async Task Commit_OnlyTheCategoriesOfTheTeamsEstimationDefaultChanged_LogsOneEntryNamingTheWholeDefaultBeforeAndAfter()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.EstimationForTeams = new EstimationBundle(CausedById, "Sizes", true, ["S", "M"]);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.EstimationForTeams = new EstimationBundle(CausedById, "Sizes", true, ["S", "M", "L"]);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Estimation default from Caused by, Sizes, categories [S, M] to Caused by, Sizes, categories [S, M, L]; 3 Teams follow it: Alpha, Bravo, Chose None; no update queued."));
        }

        [Test]
        public async Task Commit_TheCopyIsStale_LetsTheConflictThroughAndLogsAndPublishesNothing()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            connectionStoreMock.Setup(x => x.SaveChanges()).ThrowsAsync(new DbUpdateConcurrencyException("another admin saved first"));
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;
            AddAField(handle);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => subject.Commit(handle, Guid.NewGuid(), startUpdates: true, CancellationToken.None), Throws.TypeOf<DbUpdateConcurrencyException>());
                Assert.That(log.Everything, Is.Empty);
            }

            VerifyNothingWasPublished();
        }

        [Test]
        public async Task Commit_TheDefaultNamesAFieldAddedInThisSave_PointsTheDefaultAtTheStoredField()
        {
            const int StoredEpicLinkId = 77;
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            var epicLink = new AdditionalFieldDefinition { DisplayName = "Epic Link", Reference = "customfield_10008" };
            handle.Connection.AdditionalFieldDefinitions.Add(epicLink);
            handle.DefaultsAddedInThisSave[ConnectionDefaultSetting.ParentOverrideForTeams] = epicLink;
            connectionStoreMock.Setup(x => x.SaveChanges()).Callback(() => epicLink.Id = StoredEpicLinkId).Returns(Task.CompletedTask);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(handle.Connection.ParentOverrideForTeams, Is.EqualTo(StoredEpicLinkId));
                Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Parent sources default from none to Epic Link; 2 Teams follow it: Alpha, Bravo; no update queued; parent sources moved 2 Teams."));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Exactly(2));
        }

        [Test]
        public async Task Commit_PointingTheDefaultAtAFieldAddedInThisSaveFails_FailsTheSaveSayingWhichDefaultWasNotApplied()
        {
            const int StoredEpicLinkId = 77;
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            var epicLink = new AdditionalFieldDefinition { DisplayName = "Epic Link", Reference = "customfield_10008" };
            handle.Connection.AdditionalFieldDefinitions.Add(epicLink);
            handle.DefaultsAddedInThisSave[ConnectionDefaultSetting.ParentOverrideForTeams] = epicLink;
            var failure = new InvalidOperationException("the database went away");
            connectionStoreMock.SetupSequence(x => x.SaveChanges())
                .Returns(() =>
                {
                    epicLink.Id = StoredEpicLinkId;
                    return Task.CompletedTask;
                })
                .ThrowsAsync(failure);

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(thrown?.Message, Is.EqualTo("Connection Connection was saved with its new field Epic Link, but the Teams' default Parent sources could not be set to it and is now none"));
                Assert.That(thrown?.InnerException, Is.SameAs(failure));
                Assert.That(log.Everything, Is.Empty);
            }

            VerifyNothingWasPublished();
        }

        [Test]
        public async Task Commit_PointingThePortfoliosDefaultAtAFieldAddedInThisSaveFails_SaysThePortfoliosDefaultWasNotApplied()
        {
            var subject = CreateSubjectForAConnectionWithNamedTeams(new RecordingLogger<ConnectionSaveService>());
            var handle = await OpenTheOwnedConnection(subject);
            handle.DefaultsAddedInThisSave[ConnectionDefaultSetting.ParentOverrideForPortfolios] = ANewField(handle, "Epic Link");
            var failure = GivenTheSecondSaveFails();

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(thrown?.Message, Is.EqualTo("Connection Connection was saved with its new field Epic Link, but the Portfolios' default Parent sources could not be set to it and is now none"));
                Assert.That(thrown?.InnerException, Is.SameAs(failure));
            }
        }

        [Test]
        public async Task Commit_PointingBothDefaultsAtFieldsAddedInThisSaveFails_SaysNeitherDefaultWasApplied()
        {
            var subject = CreateSubjectForAConnectionWithNamedTeams(new RecordingLogger<ConnectionSaveService>());
            var handle = await OpenTheOwnedConnection(subject);
            handle.DefaultsAddedInThisSave[ConnectionDefaultSetting.ParentOverrideForTeams] = ANewField(handle, "Epic Link");
            handle.DefaultsAddedInThisSave[ConnectionDefaultSetting.ParentOverrideForPortfolios] = ANewField(handle, "Initiative Link");
            GivenTheSecondSaveFails();

            var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None));

            Assert.That(thrown?.Message, Is.EqualTo("Connection Connection was saved with its new fields Epic Link and Initiative Link, but the Teams' default Parent sources could not be set to Epic Link and the Portfolios' default Parent sources could not be set to Initiative Link; each is now none"));
        }

        private static AdditionalFieldDefinition ANewField(ConnectionSaveHandle handle, string displayName)
        {
            var field = new AdditionalFieldDefinition { DisplayName = displayName, Reference = $"customfield_{displayName.Length}" };
            handle.Connection.AdditionalFieldDefinitions.Add(field);
            return field;
        }

        private InvalidOperationException GivenTheSecondSaveFails()
        {
            var failure = new InvalidOperationException("the database went away");
            connectionStoreMock.SetupSequence(x => x.SaveChanges())
                .Returns(Task.CompletedTask)
                .ThrowsAsync(failure);
            return failure;
        }

        public enum TheTeamsParentOverride
        {
            Own,
            FollowsTheDefault,
        }

        public enum TheEdit
        {
            ChangesTheTeamsDefault,
            AddsAField,
            RenamesTheConnection,
            ChangesTheTeamsEstimationDefault,
        }

        [TestCase(TheTeamsParentOverride.Own, TheEdit.ChangesTheTeamsDefault, true, false, false)]
        [TestCase(TheTeamsParentOverride.Own, TheEdit.AddsAField, true, true, true)]
        [TestCase(TheTeamsParentOverride.Own, TheEdit.RenamesTheConnection, true, false, false)]
        [TestCase(TheTeamsParentOverride.FollowsTheDefault, TheEdit.ChangesTheTeamsDefault, true, true, false)]
        [TestCase(TheTeamsParentOverride.FollowsTheDefault, TheEdit.AddsAField, true, true, true)]
        [TestCase(TheTeamsParentOverride.FollowsTheDefault, TheEdit.RenamesTheConnection, true, false, false)]
        [TestCase(TheTeamsParentOverride.Own, TheEdit.ChangesTheTeamsDefault, false, false, false)]
        [TestCase(TheTeamsParentOverride.Own, TheEdit.AddsAField, false, false, false)]
        [TestCase(TheTeamsParentOverride.Own, TheEdit.RenamesTheConnection, false, false, false)]
        [TestCase(TheTeamsParentOverride.FollowsTheDefault, TheEdit.ChangesTheTeamsDefault, false, false, false)]
        [TestCase(TheTeamsParentOverride.FollowsTheDefault, TheEdit.AddsAField, false, false, false)]
        [TestCase(TheTeamsParentOverride.FollowsTheDefault, TheEdit.RenamesTheConnection, false, false, false)]
        [TestCase(TheTeamsParentOverride.FollowsTheDefault, TheEdit.ChangesTheTeamsEstimationDefault, true, false, false)]
        public async Task Commit_UpdatesExactlyTheOwnersWhoseFetchTheSaveMoved(TheTeamsParentOverride parentOverride, TheEdit edit, bool startUpdates, bool teamUpdates, bool portfolioUpdates)
        {
            var connection = GivenTheOwnedConnection();
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = ParentLinkId, DisplayName = "Parent Link", Reference = "customfield_10014" });
            connection.ParentOverrideForTeams = CausedById;
            var team = new Team { Id = 2, Name = "Alpha", WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection };
            if (parentOverride == TheTeamsParentOverride.Own)
            {
                team.OwningParentOverride(CausedById);
            }

            var portfolio = new Portfolio { Id = 7, Name = "Card Issuing", WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection };
            teamRepositoryMock.AnswersUnitReadsFrom(() => new List<Team> { team });
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio> { portfolio });
            var published = new List<ConnectionFetchShapeChanged>();
            domainEventDispatcherMock.Setup(x => x.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()))
                .Callback<ConnectionFetchShapeChanged, CancellationToken>((change, _) => published.Add(change))
                .Returns(Task.CompletedTask);
            var subject = CreateSubject();
            var handle = await OpenTheOwnedConnection(subject);
            Apply(edit, handle);

            await subject.Commit(handle, concurrencyToken: null, startUpdates, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(published, Has.Count.EqualTo(teamUpdates || portfolioUpdates ? 1 : 0), "One change carries every owner to update, and nothing is published when nobody is.");
                Assert.That(published.SelectMany(change => change.TeamIds), teamUpdates ? Is.EqualTo(TeamsOnTheOwnedConnection) : Is.Empty);
                Assert.That(published.SelectMany(change => change.PortfolioIds), portfolioUpdates ? Is.EqualTo(PortfoliosOnTheOwnedConnection) : Is.Empty);
            }
        }

        [Test]
        public async Task Commit_TheTeamsDefaultChangedWithUpdates_LogsHowManyWereQueued()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio>());
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Parent sources default from none to Caused by; 2 Teams follow it: Alpha, Bravo; 2 updates queued; parent sources moved 2 Teams."));
        }

        [Test]
        public async Task Commit_TheTeamsDefaultChangedForOneFollowerWithUpdates_LogsOneUpdateQueued()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log, [new Team { Id = 2, Name = "Alpha", WorkTrackingSystemConnectionId = OwnedConnectionId }]);
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio>());
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Parent sources default from none to Caused by; 1 Team follows it: Alpha; 1 update queued; parent sources moved 1 Team."));
        }

        [Test]
        public async Task Commit_BothDefaultsChangedWithUpdates_LogsForEachDefaultTheUpdatesQueuedForItsOwnGrain()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var portfolio = new Portfolio { Id = 7, Name = "Card Issuing", WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connectionReaderMock.Object.Find(OwnedConnectionId)! };
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => new List<Portfolio> { portfolio });
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;
            handle.Connection.ParentOverrideForPortfolios = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Is.EquivalentTo(EachDefaultWithTheUpdatesQueuedForItsOwnGrain));
        }

        [Test]
        public async Task Commit_RemovingAFieldTeamsOnThisConnectionChoseThemselves_IsRefusedNamingThoseTeamsInTheOrderTheyWereCreated()
        {
            var teams = new List<Team>
            {
                new Team { Id = 8, Name = "Zulu", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentOverride(CausedById),
                new Team { Id = 4, Name = "Yankee", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningEstimationField(CausedById),
                new() { Id = 6, Name = "Owns nothing", WorkTrackingSystemConnectionId = OwnedConnectionId },
                new Team { Id = 3, Name = "Elsewhere", WorkTrackingSystemConnectionId = OtherConnectionId }.OwningParentOverride(CausedById),
            };
            var subject = CreateSubjectWithOwnersOfTheCausedByField(teams, []);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Refused, Is.True);
                Assert.That(outcome.FieldsInUse.Single().Owners, Is.EqualTo(TeamsOwningCausedByInCreationOrder));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task Commit_RemovingAFieldPortfoliosOnThisConnectionChoseForAnySetting_IsRefusedNamingThosePortfoliosInTheOrderTheyWereCreated()
        {
            var portfolios = new List<Portfolio>
            {
                new Portfolio { Id = 15, Name = "Estimation", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningEstimationField(CausedById),
                new Portfolio { Id = 14, Name = "Feature Owner", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningFeatureOwnerField(CausedById),
                new Portfolio { Id = 13, Name = "Size", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningSizeEstimateField(CausedById),
                new Portfolio { Id = 12, Name = "Dependency", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningDependencyField(CausedById),
                new Portfolio { Id = 11, Name = "Parent Override", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentOverride(CausedById),
                new() { Id = 10, Name = "Owns nothing", WorkTrackingSystemConnectionId = OwnedConnectionId },
                new Portfolio { Id = 9, Name = "Elsewhere", WorkTrackingSystemConnectionId = OtherConnectionId }.OwningParentOverride(CausedById),
            };
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], portfolios);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Refused, Is.True);
                Assert.That(outcome.FieldsInUse.Single().Owners, Is.EqualTo(PortfoliosOwningCausedByInCreationOrder));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [TestCase(1, TestName = "Commit_RemovingTheSecondFieldOfATeamsList_IsRefusedNamingTheTeam")]
        [TestCase(2, TestName = "Commit_RemovingTheThirdFieldOfATeamsList_IsRefusedNamingTheTeam")]
        [TestCase(0, TestName = "Commit_RemovingTheFirstFieldOfATeamsList_IsRefusedNamingTheTeam")]
        public async Task Commit_RemovingAFieldATeamLists_IsRefusedNamingTheTeam(int position)
        {
            var teams = new List<Team>
            {
                new Team { Id = 8, Name = "Zulu", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentSources(AListWithCausedByAt(position)),
                new Team { Id = 3, Name = "Elsewhere", WorkTrackingSystemConnectionId = OtherConnectionId }.OwningParentSources(AListWithCausedByAt(position)),
            };
            var subject = CreateSubjectWithOwnersOfTheCausedByField(teams, []);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Refused, Is.True);
                Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo("\"Caused by\" cannot be removed. Zulu uses it as its own. Nothing was saved."));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [TestCase(1, TestName = "Commit_RemovingTheSecondFieldOfAPortfoliosList_IsRefusedNamingThePortfolio")]
        [TestCase(2, TestName = "Commit_RemovingTheThirdFieldOfAPortfoliosList_IsRefusedNamingThePortfolio")]
        [TestCase(0, TestName = "Commit_RemovingTheFirstFieldOfAPortfoliosList_IsRefusedNamingThePortfolio")]
        public async Task Commit_RemovingAFieldAPortfolioLists_IsRefusedNamingThePortfolio(int position)
        {
            var portfolios = new List<Portfolio>
            {
                new Portfolio { Id = 11, Name = "Card Issuing", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentSources(AListWithCausedByAt(position)),
                new Portfolio { Id = 9, Name = "Elsewhere", WorkTrackingSystemConnectionId = OtherConnectionId }.OwningParentSources(AListWithCausedByAt(position)),
            };
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], portfolios);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Refused, Is.True);
                Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo("\"Caused by\" cannot be removed. Card Issuing uses it as its own. Nothing was saved."));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task Commit_RemovingAFieldATeamListedBeforeItWentBackToTheDefault_IsSaved()
        {
            var team = new Team { Id = 8, Name = "Zulu", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentSources(AListWithCausedByAt(0));
            team.FollowParentOverrideDefault();
            var subject = CreateSubjectWithOwnersOfTheCausedByField([team], []);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            Assert.That(outcome.Refused, Is.False, "A Team back on the default holds no list of its own, so it no longer uses the field.");
            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Once);
        }

        [Test]
        public async Task Commit_TheParentDefaultChangedButTheListsCouldNotBeReadBack_LogsThatTheCountIsNotKnown()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            List<Team> teams = [new() { Id = 2, Name = "Alpha", WorkTrackingSystemConnectionId = OwnedConnectionId }];
            var subject = CreateSubjectForAConnectionWithNamedTeams(log, teams);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;
            teamRepositoryMock.SetupSequence(x => x.StoredOnConnection(It.IsAny<int>()))
                .Throws(new InvalidOperationException("the database went away"))
                .Returns(teams);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Some.EndsWith("; no update queued; parent sources moved an unknown number of Teams."));
        }

        [Test]
        public async Task Commit_PublishingFailsAfterTheParentDefaultChanged_StillLogsHowManyTheListMoved()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            domainEventDispatcherMock.Setup(x => x.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("the queue went away"));
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Some.EndsWith("; no update queued; parent sources moved 2 Teams."));
        }

        [Test]
        public async Task Commit_TheParentDefaultChangedWhileOneTeamKeepsItsOwnList_CountsOnlyTheOwnersTheListMoved()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log,
            [
                new() { Id = 2, Name = "Alpha", WorkTrackingSystemConnectionId = OwnedConnectionId },
                new Team { Id = 5, Name = "Bravo", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentSources(AListWithCausedByAt(1)),
            ]);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;
            AddAField(handle);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Parent sources default from none to Caused by; 1 Team follows it: Alpha; 2 updates queued; parent sources moved 1 Team."));
        }

        [Test]
        public async Task Commit_RemovingTheFieldOnlyTheTeamsDefaultNames_IsRefusedNamingThatDefault()
        {
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], []);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.ParentOverrideForTeams = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Refused, Is.True);
                Assert.That(outcome.FieldsInUse.Single().Defaults.Single(), Is.EqualTo("Teams' Parent sources"));
                Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(
                    "\"Caused by\" cannot be removed. It is the Teams' Parent sources default. Nothing was saved."));
            }

            connectionStoreMock.Verify(x => x.SaveChanges(), Times.Never);
        }

        [Test]
        public async Task Commit_RemovingTheFieldThePortfoliosDefaultNames_IsRefusedNamingThatDefault()
        {
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], []);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.ParentOverrideForPortfolios = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome.Refused, Is.True);
                Assert.That(outcome.FieldsInUse.Single().Defaults.Single(), Is.EqualTo("Portfolios' Parent sources"));
                Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(
                    "\"Caused by\" cannot be removed. It is the Portfolios' Parent sources default. Nothing was saved."));
            }
        }

        [Test]
        public async Task Commit_RemovingAFieldBothDefaultsName_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Staff");
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], []);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.ParentOverrideForTeams = CausedById;
            connectionReaderMock.Object.Find(OwnedConnectionId)!.ParentOverrideForPortfolios = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(
                "\"Caused by\" cannot be removed. It is the Squads' Parent sources default and the Staff's Parent sources default. Nothing was saved."));
        }

        [Test]
        public async Task Commit_RemovingTheFieldThePortfoliosDependencyDefaultNames_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], []);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.DependencyFieldForPortfolios = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(
                "\"Caused by\" cannot be removed. It is the Programs' Dependency Field default. Nothing was saved."));
        }

        [Test]
        public async Task Commit_RemovingTheFieldThePortfoliosSizeEstimateDefaultNames_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], []);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.SizeEstimateFieldForPortfolios = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(
                "\"Caused by\" cannot be removed. It is the Programs' Size Estimate Field default. Nothing was saved."));
        }

        [Test]
        public async Task Commit_RemovingTheFieldThePortfoliosFeatureOwnerDefaultNames_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs", feature: "Epic");
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], []);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.FeatureOwnerFieldForPortfolios = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(
                "\"Caused by\" cannot be removed. It is the Programs' Epic Owner Field default. Nothing was saved."));
        }

        [Test]
        public async Task Commit_RemovingTheFieldThePortfoliosEstimationDefaultNames_IsRefusedInTheWordsThisInstanceUses()
        {
            GivenThisInstanceCalls("Squad", "Squads", "Program", "Programs");
            var subject = CreateSubjectWithOwnersOfTheCausedByField([], []);
            connectionReaderMock.Object.Find(OwnedConnectionId)!.EstimationForPortfolios = new EstimationBundle(CausedById, "Points", false, []);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.AdditionalFieldDefinitions.RemoveAll(field => field.Id == CausedById);

            var outcome = await subject.Commit(handle, null, startUpdates: false, CancellationToken.None);

            Assert.That(AdditionalFieldInUse.Refusal(outcome.FieldsInUse), Is.EqualTo(
                "\"Caused by\" cannot be removed. It is the Programs' Estimation default. Nothing was saved."));
        }

        [Test]
        public async Task Commit_TheTeamsEstimationDefaultSetToANumericField_LogsTheFieldAndUnitWithoutItsCategories()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.EstimationForTeams = new EstimationBundle(CausedById, "Points", false, ["S", "M"]);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Teams' Estimation default from none to Caused by, Points; 3 Teams follow it: Alpha, Bravo, Chose None; no update queued."));
        }

        private static ParentSources AListWithCausedByAt(int position)
        {
            List<ParentSourceEntry> entries = [ParentSourceEntry.Field(ParentLinkId), ParentSourceEntry.TrackerParent];
            entries.Insert(position, ParentSourceEntry.Field(CausedById));
            return ParentSources.Of(entries).List!;
        }

        private void GivenThisInstanceCalls(string team, string teams, string portfolio, string portfolios, string feature = "Feature")
            => terminologyServiceMock.Setup(x => x.GetAll()).Returns(
            [
                new TerminologyEntry { Id = 1, Key = "team", DefaultValue = "Team", Value = team },
                new TerminologyEntry { Id = 2, Key = "teams", DefaultValue = "Teams", Value = teams },
                new TerminologyEntry { Id = 3, Key = "portfolio", DefaultValue = "Portfolio", Value = portfolio },
                new TerminologyEntry { Id = 4, Key = "portfolios", DefaultValue = "Portfolios", Value = portfolios },
                new TerminologyEntry { Id = 5, Key = "feature", DefaultValue = "Feature", Value = feature },
            ]);

        private ConnectionSaveService CreateSubjectWithOwnersOfTheCausedByField(List<Team> teams, List<Portfolio> portfolios)
        {
            var connection = GivenTheOwnedConnection();
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            var elsewhere = new WorkTrackingSystemConnection { Id = OtherConnectionId, Name = "Elsewhere" };

            foreach (var owner in teams.Cast<Unit>().Concat(portfolios))
            {
                owner.StoredOn = owner.WorkTrackingSystemConnectionId == OwnedConnectionId ? connection : elsewhere;
            }

            teamRepositoryMock.AnswersUnitReadsFrom(() => teams);
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => portfolios);

            return CreateSubject();
        }

        private static void Apply(TheEdit edit, ConnectionSaveHandle handle)
        {
            switch (edit)
            {
                case TheEdit.ChangesTheTeamsDefault:
                    handle.Connection.ParentOverrideForTeams = ParentLinkId;
                    break;
                case TheEdit.AddsAField:
                    AddAField(handle);
                    break;
                case TheEdit.RenamesTheConnection:
                    handle.Connection.Name = "Renamed";
                    break;
                case TheEdit.ChangesTheTeamsEstimationDefault:
                    handle.Connection.EstimationForTeams = new EstimationBundle(CausedById, "Points", false, []);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(edit), edit, "An edit this table does not know");
            }
        }

        private ConnectionSaveService CreateSubjectForAConnectionWithNamedTeams(RecordingLogger<ConnectionSaveService> log, List<Team>? teamsOnTheConnection = null, int? defaultBeforeSave = null)
        {
            var connection = new WorkTrackingSystemConnection { Id = OwnedConnectionId, Name = "Connection", ParentOverrideForTeams = defaultBeforeSave };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            connectionReaderMock.Setup(x => x.Find(OwnedConnectionId)).Returns(connection);

            var teams = teamsOnTheConnection ??
            [
                new() { Id = 5, Name = "Bravo", WorkTrackingSystemConnectionId = OwnedConnectionId },
                new() { Id = 2, Name = "Alpha", WorkTrackingSystemConnectionId = OwnedConnectionId },
                new Team { Id = 9, Name = "Chose None", WorkTrackingSystemConnectionId = OwnedConnectionId }.OwningParentOverride(null),
                new() { Id = 3, Name = "Elsewhere", WorkTrackingSystemConnectionId = OtherConnectionId },
            ];
            foreach (var team in teams.Where(owner => owner.WorkTrackingSystemConnectionId == OwnedConnectionId))
            {
                team.StoredOn = connection;
            }

            teamRepositoryMock.AnswersUnitReadsFrom(() => teams);

            return new(connectionReaderMock.Object, connectionStoreMock.Object, predefinedFieldsMock.Object, new UnitReader(teamRepositoryMock.Object, portfolioRepositoryMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), domainEventDispatcherMock.Object, new Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.DefaultsNamingFields(terminologyServiceMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), log);
        }

        private WorkTrackingSystemConnection GivenTheOwnedConnection()
        {
            var connection = new WorkTrackingSystemConnection { Id = OwnedConnectionId, Name = "Connection" };
            connectionReaderMock.Setup(x => x.Find(OwnedConnectionId)).Returns(connection);
            return connection;
        }

        private ConnectionSaveService CreateSubjectForAConnectionWithOwnersHereAndElsewhere()
        {
            var connection = GivenTheOwnedConnection();
            var elsewhere = new WorkTrackingSystemConnection { Id = OtherConnectionId, Name = "Elsewhere" };

            var teams = new List<Team>
            {
                new() { Id = 2, WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection },
                new() { Id = 3, WorkTrackingSystemConnectionId = OtherConnectionId, StoredOn = elsewhere },
            };
            var portfolios = new List<Portfolio>
            {
                new() { Id = 7, WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection },
                new() { Id = 8, WorkTrackingSystemConnectionId = OtherConnectionId, StoredOn = elsewhere },
            };
            teamRepositoryMock.AnswersUnitReadsFrom(() => teams);
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => portfolios);

            return CreateSubject();
        }

        public enum APortfoliosFieldDefault
        {
            Dependency,
            SizeEstimate,
            FeatureOwner,
        }

        [TestCase(APortfoliosFieldDefault.Dependency, "Dependency Field")]
        [TestCase(APortfoliosFieldDefault.SizeEstimate, "Size Estimate Field")]
        [TestCase(APortfoliosFieldDefault.FeatureOwner, "Feature Owner Field")]
        public async Task Commit_ThePortfoliosFieldDefaultChangedWithUpdates_QueuesOnlyThePortfoliosThatFollowItAndNamesThem(APortfoliosFieldDefault which, string named)
        {
            var connection = GivenTheOwnedConnection();
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = CausedById, DisplayName = "Caused by", Reference = "customfield_10500" });
            var follower = new Portfolio { Id = 7, Name = "Card Issuing", WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection };
            var owner = new Portfolio { Id = 8, Name = "Merchant Onboarding", WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection };
            switch (which)
            {
                case APortfoliosFieldDefault.Dependency:
                    owner.OwnDependencyField(TheListedField);
                    break;
                case APortfoliosFieldDefault.SizeEstimate:
                    owner.OwnSizeEstimateField(TheListedField);
                    break;
                case APortfoliosFieldDefault.FeatureOwner:
                    owner.OwnFeatureOwnerField(TheListedField);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(which), which, null);
            }

            var portfolios = new List<Portfolio> { follower, owner };
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => portfolios);
            teamRepositoryMock.AnswersUnitReadsFrom(() => new List<Team>());
            var published = new List<ConnectionFetchShapeChanged>();
            domainEventDispatcherMock.Setup(x => x.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()))
                .Callback<ConnectionFetchShapeChanged, CancellationToken>((change, _) => published.Add(change))
                .Returns(Task.CompletedTask);
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = new ConnectionSaveService(connectionReaderMock.Object, connectionStoreMock.Object, predefinedFieldsMock.Object, new UnitReader(teamRepositoryMock.Object, portfolioRepositoryMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), domainEventDispatcherMock.Object, new Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.DefaultsNamingFields(terminologyServiceMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), log);
            var handle = await OpenTheOwnedConnection(subject);
            switch (which)
            {
                case APortfoliosFieldDefault.Dependency:
                    handle.Connection.DependencyFieldForPortfolios = CausedById;
                    break;
                case APortfoliosFieldDefault.SizeEstimate:
                    handle.Connection.SizeEstimateFieldForPortfolios = CausedById;
                    break;
                case APortfoliosFieldDefault.FeatureOwner:
                    handle.Connection.FeatureOwnerFieldForPortfolios = CausedById;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(which), which, null);
            }

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(published, Has.Count.EqualTo(1));
                Assert.That(published.SelectMany(change => change.PortfolioIds), Is.EqualTo(new[] { follower.Id }), "Only the Portfolio that follows the default is updated.");
                Assert.That(published.SelectMany(change => change.TeamIds), Is.Empty);
                Assert.That(log.Written(LogLevel.Information), Has.Some.Contains($"Portfolios' {named} default").And.Some.Contains("1 Portfolio follows it: Card Issuing; 1 update queued"));
            }
        }

        // Alpha and Bravo follow the Teams' default, Chose None owns an empty one; Card Issuing follows the
        // Portfolios' default and Merchant Onboarding owns its own.
        private (ConnectionSaveService Subject, RecordingLogger<ConnectionSaveService> Log, List<ConnectionFetchShapeChanged> Published) AConnectionWithFollowingAndOwningTeamsAndPortfolios()
        {
            var log = new RecordingLogger<ConnectionSaveService>();
            var subject = CreateSubjectForAConnectionWithNamedTeams(log);
            var connection = connectionReaderMock.Object.Find(OwnedConnectionId)!;
            var owningPortfolio = new Portfolio { Id = 8, Name = "Merchant Onboarding", WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection };
            owningPortfolio.OwnParentOverride(ParentLinkId);
            var portfolios = new List<Portfolio>
            {
                new() { Id = 7, Name = "Card Issuing", WorkTrackingSystemConnectionId = OwnedConnectionId, StoredOn = connection },
                owningPortfolio,
            };
            portfolioRepositoryMock.AnswersUnitReadsFrom(() => portfolios);
            var published = new List<ConnectionFetchShapeChanged>();
            domainEventDispatcherMock.Setup(x => x.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()))
                .Callback<ConnectionFetchShapeChanged, CancellationToken>((change, _) => published.Add(change))
                .Returns(Task.CompletedTask);
            return (subject, log, published);
        }

        [Test]
        public async Task Commit_TheTeamsDefaultChangedWithUpdates_UpdatesTheFollowersAndNeitherTheOwnersNorThePortfolios()
        {
            var (subject, _, published) = AConnectionWithFollowingAndOwningTeamsAndPortfolios();
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(published, Has.Count.EqualTo(1), "One change carries every follower to update.");
                Assert.That(published.SelectMany(change => change.TeamIds), Is.EquivalentTo(TheTwoFollowingTeams), "Alpha and Bravo follow the default; Chose None owns its field.");
                Assert.That(published.SelectMany(change => change.PortfolioIds), Is.Empty, "The Portfolios hold a default of their own.");
            }
        }

        [Test]
        public async Task Commit_TheTeamsDefaultChangedWithUpdates_NamesNoPortfolioInItsLogEntry()
        {
            var (subject, log, _) = AConnectionWithFollowingAndOwningTeamsAndPortfolios();
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForTeams = CausedById;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            var written = log.Written(LogLevel.Information);
            using (Assert.EnterMultipleScope())
            {
                Assert.That(written, Has.Count.EqualTo(1));
                Assert.That(written.Single(), Does.Not.Contain("Portfolio").And.Not.Contain("Card Issuing").And.Not.Contain("Merchant Onboarding"));
            }
        }

        [Test]
        public async Task Commit_ThePortfoliosDefaultLeftAsItWas_LogsNothingAndPublishesNothing()
        {
            var (subject, log, _) = AConnectionWithFollowingAndOwningTeamsAndPortfolios();
            connectionReaderMock.Object.Find(OwnedConnectionId)!.ParentOverrideForPortfolios = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.Name = "Renamed";

            await subject.Commit(handle, concurrencyToken: null, startUpdates: true, CancellationToken.None);

            Assert.That(log.Everything, Is.Empty);
            VerifyNothingWasPublished();
        }

        [Test]
        public async Task Commit_ThePortfoliosDefaultCleared_LogsOneEntryNamingTheFieldItWas()
        {
            var (subject, log, _) = AConnectionWithFollowingAndOwningTeamsAndPortfolios();
            connectionReaderMock.Object.Find(OwnedConnectionId)!.ParentOverrideForPortfolios = CausedById;
            var handle = await OpenTheOwnedConnection(subject);
            handle.Connection.ParentOverrideForPortfolios = null;

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Portfolios' Parent sources default from Caused by to none; 1 Portfolio follows it: Card Issuing; no update queued; parent sources moved 1 Portfolio."));
        }

        [Test]
        public async Task Commit_ThePortfoliosDefaultNamesAFieldAddedInThisSave_PointsOnlyThePortfoliosDefaultAtTheStoredField()
        {
            const int StoredEpicLinkId = 77;
            var (subject, log, _) = AConnectionWithFollowingAndOwningTeamsAndPortfolios();
            var handle = await OpenTheOwnedConnection(subject);
            var epicLink = new AdditionalFieldDefinition { DisplayName = "Epic Link", Reference = "customfield_10008" };
            handle.Connection.AdditionalFieldDefinitions.Add(epicLink);
            handle.DefaultsAddedInThisSave[ConnectionDefaultSetting.ParentOverrideForPortfolios] = epicLink;
            connectionStoreMock.Setup(x => x.SaveChanges()).Callback(() => epicLink.Id = StoredEpicLinkId).Returns(Task.CompletedTask);

            await subject.Commit(handle, concurrencyToken: null, startUpdates: false, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(handle.Connection.ParentOverrideForPortfolios, Is.EqualTo(StoredEpicLinkId));
                Assert.That(handle.Connection.ParentOverrideForTeams, Is.Null, "The Teams' default is a default of its own.");
                Assert.That(log.Written(LogLevel.Information), Has.Count.EqualTo(1).And.Contains("Connection Connection changed the Portfolios' Parent sources default from none to Epic Link; 1 Portfolio follows it: Card Issuing; no update queued; parent sources moved 1 Portfolio."));
            }
        }

        private static async Task<ConnectionSaveHandle> OpenTheOwnedConnection(ConnectionSaveService subject)
        {
            var handle = await subject.Open(OwnedConnectionId, CancellationToken.None);
            Assert.That(handle, Is.Not.Null);
            return handle!;
        }

        private static void AddAField(ConnectionSaveHandle handle)
            => handle.Connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Sprint", Reference = "System.Sprint" });

        private void VerifyNothingWasPublished()
            => domainEventDispatcherMock.Verify(
                x => x.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()),
                Times.Never);

        private ConnectionSaveService CreateSubject()
            => new(connectionReaderMock.Object, connectionStoreMock.Object, predefinedFieldsMock.Object, new UnitReader(teamRepositoryMock.Object, portfolioRepositoryMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), domainEventDispatcherMock.Object, new Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections.DefaultsNamingFields(terminologyServiceMock.Object, Moq.Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>()), loggerMock.Object);
    }
}
