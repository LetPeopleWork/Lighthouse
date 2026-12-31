using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Microsoft.AspNetCore.Mvc;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Lighthouse.Backend.Platform.Encryption;
using Moq;

namespace Lighthouse.Backend.Tests.API
{
    [TestFixture]
    public class ConnectionReadIsReadOnlyTest
    {
        private const int ConnectionId = 12;
        private const int StoredFlaggedId = 77;
        private const string StaleReference = "customfield_stale";
        private const string ResolvedReference = "customfield_10021";

        private Mock<IConnectionStore> store = null!;
        private Mock<IConnectionReader> reader = null!;
        private Mock<IWorkTrackingConnector> connector = null!;

        [SetUp]
        public void Setup()
        {
            store = new Mock<IConnectionStore>();
            reader = new Mock<IConnectionReader>();
            connector = new Mock<IWorkTrackingConnector>();
        }

        [Test]
        public async Task ReadingAConnectionWhoseFlaggedFieldIsStale_ShowsItOnceWithItsStoredIdAndTheResolvedReference_AndStoresNothing()
        {
            var connection = AJiraConnectionStoring(new AdditionalFieldDefinition { Id = StoredFlaggedId, DisplayName = "Flagged", Reference = StaleReference, IsPredefined = true });
            var before = StoredStateOf(connection);

            var served = await TheSystemAdminReads(connection);

            using (Assert.EnterMultipleScope())
            {
                var flagged = served.AdditionalFieldDefinitions!.Where(field => field.DisplayName == "Flagged").ToList();
                Assert.That(flagged, Has.Count.EqualTo(1), "The connection must show its predefined Flagged field exactly once.");
                Assert.That(flagged.Single().Id, Is.EqualTo(StoredFlaggedId), "The shown Flagged field must carry the id of the stored row, which rules and defaults refer to.");
                Assert.That(flagged.Single().IsPredefined, Is.True, "The Flagged field must stay predefined.");
                Assert.That(flagged.Single().Reference, Is.EqualTo(ResolvedReference), "The shown reference must be the one the tracker connector resolves, not the stale stored one.");
            }

            AssertReadStoredNothing(connection, before);
        }

        [Test]
        public async Task ReadingAConnectionWithoutAFlaggedRow_StoresNothingAndInventsNoFieldWithoutAnId()
        {
            var connection = AJiraConnectionStoring();
            var before = StoredStateOf(connection);

            var served = await TheSystemAdminReads(connection);

            Assert.That(served.AdditionalFieldDefinitions!.Where(field => field.Id == 0), Is.Empty, "A read must not show a field that has no stored id.");
            AssertReadStoredNothing(connection, before);
        }

        [Test]
        public async Task ReadingAConnectionWhoseFlaggedFieldIsUpToDate_ShowsItUnchangedAndStoresNothing()
        {
            var connection = AJiraConnectionStoring(new AdditionalFieldDefinition { Id = StoredFlaggedId, DisplayName = "Flagged", Reference = ResolvedReference, IsPredefined = true });
            var before = StoredStateOf(connection);

            var served = await TheSystemAdminReads(connection);

            var flagged = served.AdditionalFieldDefinitions!.Single(field => field.DisplayName == "Flagged");
            using (Assert.EnterMultipleScope())
            {
                Assert.That(flagged.Id, Is.EqualTo(StoredFlaggedId));
                Assert.That(flagged.Reference, Is.EqualTo(ResolvedReference));
            }

            AssertReadStoredNothing(connection, before);
        }

        [Test]
        public async Task ReadingAConnectionWhoseTrackerHasNoPredefinedFields_ShowsItsStoredFieldsAsTheyAreAndStoresNothing()
        {
            var connection = new WorkTrackingSystemConnection { Id = ConnectionId, Name = "Linear", WorkTrackingSystem = WorkTrackingSystems.Linear, ConcurrencyToken = Guid.NewGuid() };
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { Id = 5, DisplayName = "Squad", Reference = "squad" });
            reader.Setup(x => x.Find(ConnectionId)).Returns(connection);
            connector.Setup(x => x.GetPredefinedAdditionalFields(connection)).Returns([]);
            var before = StoredStateOf(connection);

            var served = await TheSystemAdminReads(connection);

            var squad = served.AdditionalFieldDefinitions!.Single();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(squad.Id, Is.EqualTo(5));
                Assert.That(squad.DisplayName, Is.EqualTo("Squad"));
                Assert.That(squad.Reference, Is.EqualTo("squad"));
            }

            AssertReadStoredNothing(connection, before);
        }

        [Test]
        public async Task CreatingAJiraConnection_StoresItWithOneFlaggedRowCarryingTheResolvedReference()
        {
            var added = await TheSystemAdminCreates(WorkTrackingSystems.Jira, [new AdditionalFieldDefinition { DisplayName = "Flagged", Reference = ResolvedReference, IsPredefined = true }]);

            var flagged = added.AdditionalFieldDefinitions.Where(field => field.IsPredefined).ToList();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(flagged, Has.Count.EqualTo(1), "A new Jira connection must be stored with its predefined Flagged field, so a later read has a row with a stable id to show.");
                Assert.That(flagged.Single().DisplayName, Is.EqualTo("Flagged"));
                Assert.That(flagged.Single().Reference, Is.EqualTo(ResolvedReference), "The stored reference must be the one the tracker connector resolves.");
            }
        }

        [Test]
        public async Task CreatingAConnectionOfATrackerWithoutPredefinedFields_StoresItWithoutAnyPredefinedRow()
        {
            var added = await TheSystemAdminCreates(WorkTrackingSystems.Csv, []);

            Assert.That(added.AdditionalFieldDefinitions.Where(field => field.IsPredefined), Is.Empty, "A tracker that contributes no predefined field must not get one on create.");
        }

        private async Task<WorkTrackingSystemConnection> TheSystemAdminCreates(WorkTrackingSystems system, AdditionalFieldDefinition[] resolvedByTheConnector)
        {
            connector.Setup(x => x.GetPredefinedAdditionalFields(It.IsAny<WorkTrackingSystemConnection>())).Returns(resolvedByTheConnector);
            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(x => x.GetWorkTrackingConnector(system)).Returns(connector.Object);
            WorkTrackingSystemConnection? added = null;
            store.Setup(x => x.Add(It.IsAny<WorkTrackingSystemConnection>())).Callback<WorkTrackingSystemConnection>(connection => added = connection);
            var usage = Mock.Of<IWorkTrackingSystemConnectionUsage>(u => u.ByConnection() == new Dictionary<int, ConnectionUsage>());
            var subject = new WorkTrackingSystemConnectionsController(Mock.Of<IOfferedTrackers>(), Mock.Of<IWorkTrackingSystemFactory>(), reader.Object, new ConnectionList(reader.Object, Mock.Of<IOAuthCredentialReader>(), Mock.Of<ICryptoService>()), ConnectionChangesOver.ThisStore(store.Object, factory.Object, Mock.Of<ILicenseService>()), new ConnectionAddress(), Mock.Of<ILicenseService>(), usage, Mock.Of<IConnectionValidationService>());

            await subject.CreateNewWorkTrackingSystemConnectionAsync(new WorkTrackingSystemConnectionDto { Name = "New", WorkTrackingSystem = system });

            return added!;
        }

        private WorkTrackingSystemConnection AJiraConnectionStoring(params AdditionalFieldDefinition[] stored)
        {
            var connection = new WorkTrackingSystemConnection { Id = ConnectionId, Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira, ConcurrencyToken = Guid.NewGuid() };
            connection.AdditionalFieldDefinitions.AddRange(stored);
            reader.Setup(x => x.Find(ConnectionId)).Returns(connection);
            connector.Setup(x => x.GetPredefinedAdditionalFields(connection))
                .Returns([new AdditionalFieldDefinition { DisplayName = "Flagged", Reference = ResolvedReference, IsPredefined = true }]);
            return connection;
        }

        private async Task<WorkTrackingSystemConnectionDto> TheSystemAdminReads(WorkTrackingSystemConnection connection)
        {
            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(x => x.GetWorkTrackingConnector(connection.WorkTrackingSystem)).Returns(connector.Object);
            var units = new UnitReader(UnitRepositoryDoubles.Teams().Object, UnitRepositoryDoubles.Portfolios().Object, Mock.Of<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery>());
            var subject = new WorkTrackingSystemConnectionController(reader.Object, new ConnectionRemoval(reader.Object, store.Object, new ConnectionInUsePolicy(units)), factory.Object, ConnectionChangesOver.TheseSaves(Mock.Of<IConnectionSaveService>(), factory.Object, Mock.Of<ILicenseService>()));

            var result = await subject.GetWorkTrackingSystemConnection(ConnectionId);

            return (WorkTrackingSystemConnectionDto)((OkObjectResult)result.Result!).Value!;
        }

        private static StoredState StoredStateOf(WorkTrackingSystemConnection connection)
            => new(connection.AdditionalFieldDefinitions.Select(field => (field.Id, field.DisplayName, field.Reference, field.IsPredefined)).ToList(), connection.ConcurrencyToken);

        private void AssertReadStoredNothing(WorkTrackingSystemConnection connection, StoredState before)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StoredStateOf(connection).Rows, Is.EqualTo(before.Rows), "A read must leave every stored additional field row, its reference included, as it was.");
                Assert.That(connection.ConcurrencyToken, Is.EqualTo(before.Token), "A read must not move the connection's concurrency token.");
                store.VerifyNoOtherCalls();
            }
        }

        private sealed record StoredState(List<(int Id, string DisplayName, string Reference, bool IsPredefined)> Rows, Guid Token);
    }
}
