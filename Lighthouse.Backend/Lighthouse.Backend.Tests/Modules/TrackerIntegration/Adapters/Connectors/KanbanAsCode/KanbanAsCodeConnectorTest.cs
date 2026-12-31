using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Moq;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    [TestFixture]
    public class KanbanAsCodeConnectorTest
    {
        private RepositoryInMemory repository = null!;

        private KanbanAsCodeConnector connector = null!;

        [SetUp]
        public void SetUp()
        {
            repository = new RepositoryInMemory();
            connector = new KanbanAsCodeConnector(repository, Mock.Of<ICryptoService>(crypto => crypto.Decrypt("sealed") == "the-token"));
        }

        [TestCase(new[] { "a" }, "a/workflow.md cannot be used: state 'next' has no category.")]
        [TestCase(new[] { "a", "b" }, "a/workflow.md cannot be used: state 'next' has no category. b/workflow.md cannot be used: state 'next' has no category.")]
        public async Task ARepositoryWithOnlyBrokenWorkflowFiles_IsRefusedWithWhatIsWrongInEach(string[] folders, string message)
        {
            foreach (var folder in folders)
            {
                repository.Add($"{folder}/workflow.md", WithHeader($"key: {folder}\nstates: [{{ id: next }}]", Policies));
            }

            repository.Add("docs/workflow.md", "How we work, in prose.");

            Assert.That((await connector.ValidateConnection(AConnection())).Message, Is.EqualTo(message));
        }

        [Test]
        public async Task OneBrokenWorkflowFileBesideAUsableOne_DoesNotRefuseTheRepository()
        {
            repository.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", Policies)).Add("old/workflow.md", WithHeader("key: OLD\nstates: [{ id: next }]", Policies));

            Assert.That((await connector.ValidateConnection(AConnection())).IsValid, Is.True);
        }

        [TestCase(AuthenticationMethodKeys.KanbanAsCodeToken, "Basic")]
        [TestCase(AuthenticationMethodKeys.KanbanAsCodeOpen, null)]
        public async Task ATokenIsSentOnlyByTheWayInThatHasOne(string way, string? scheme)
        {
            repository.Add(TheWorkflowPath, WithHeader($"key: LH1\n{States}", Policies));

            await connector.ValidateConnection(AConnection(way));

            using var request = repository.AskedAt!.RequestTo("/info/refs", content: null);
            Assert.That(request.Headers.Authorization?.Scheme, Is.EqualTo(scheme));
        }

        private static WorkTrackingSystemConnection AConnection(string way = AuthenticationMethodKeys.KanbanAsCodeOpen)
        {
            var connection = new WorkTrackingSystemConnection { WorkTrackingSystem = WorkTrackingSystems.KanbanAsCode, AuthenticationMethodKey = way };
            connection.Options.AddRange(
            [
                new WorkTrackingSystemConnectionOption { Key = CardRepositoryOptionNames.Address, Value = "https://git.example.test/backlog" },
                new WorkTrackingSystemConnectionOption { Key = CardRepositoryOptionNames.AccessToken, Value = "sealed", IsSecret = true },
            ]);
            return connection;
        }
    }
}
