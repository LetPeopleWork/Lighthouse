using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.LevelDefaults;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.LevelDefaults
{
    [TestFixture]
    public class LevelDefaultsAdministrationServiceTest
    {
        private const int ConnectionId = 7;

        private const int EpicLink = 101;

        private static readonly int[] ThePaymentsTeam = [3];

        private static readonly string[] TheFailureToTellTheUnits =
        [
            "The level defaults of connection 7 were saved, but the units whose fetch moved could not be told to update now; they pick up the change at their next scheduled update",
        ];

        private OrganisationStructure? structure;

        private Mock<IDomainEventDispatcher> dispatcher = null!;

        private RecordingLogger<LevelDefaultsAdministrationService> logger = null!;

        [SetUp]
        public void SetUp()
        {
            structure = OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features"));
            dispatcher = new Mock<IDomainEventDispatcher>();
            logger = new RecordingLogger<LevelDefaultsAdministrationService>();
        }

        [Test]
        public async Task Before_the_first_start_has_built_the_levels_no_level_is_read_or_edited()
        {
            structure = null;

            var read = await SubjectOnAJiraConnectionWithOneFollowingTeam().Read(ConnectionId, CancellationToken.None);
            var edited = await SetTheTeamsParentSources();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(((LevelDefaultsRead.Found)read).Levels, Is.Empty);
            Assert.That(edited, Is.InstanceOf<LevelDefaultsWriteOutcome.LevelNotFound>());
        }

        [Test]
        public async Task A_save_whose_units_cannot_be_told_to_update_is_still_done_and_logs_the_failure()
        {
            dispatcher.Setup(events => events.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("the update queue is gone"));

            var done = (LevelDefaultsWriteOutcome.Done)await SetTheTeamsParentSources();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(done.UnitsWhoseFetchMoved, Is.EqualTo(ThePaymentsTeam));
            Assert.That(done.UpdatesQueued, Is.Zero);
            Assert.That(logger.Written(LogLevel.Error), Is.EqualTo(TheFailureToTellTheUnits));
        }

        private Task<LevelDefaultsWriteOutcome> SetTheTeamsParentSources()
        {
            var edit = new LevelDefaultsEdit(new Dictionary<SharedSetting, LevelDefaultValue>
            {
                [SharedSetting.ParentSources] = new LevelDefaultValue.OfParentSources([ParentSourceEntry.Field(EpicLink)]),
            });
            return SubjectOnAJiraConnectionWithOneFollowingTeam().Set(ConnectionId, LevelId.Team, edit, null, startUpdates: true, CancellationToken.None);
        }

        private LevelDefaultsAdministrationService SubjectOnAJiraConnectionWithOneFollowingTeam()
        {
            var connection = new WorkTrackingSystemConnection { Id = ConnectionId, Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = EpicLink, DisplayName = "Epic Link", Reference = "customfield_1" });
            var connections = new Mock<IConnectionReader>();
            connections.Setup(reader => reader.Find(ConnectionId)).Returns(connection);
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(structure);
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.TeamsStoredOnConnection(ConnectionId)).Returns([new Team { Id = 3, Name = "Payments", WorkTrackingSystemConnectionId = ConnectionId }]);
            units.Setup(reader => reader.PortfoliosStoredOnConnection(ConnectionId)).Returns([]);
            var terminology = new Mock<ITerminologyService>();
            terminology.Setup(service => service.GetAll()).Returns([]);
            return new LevelDefaultsAdministrationService(connections.Object, Mock.Of<IConnectionStore>(), structureStore.Object, units.Object, dispatcher.Object, terminology.Object, logger);
        }
    }
}
