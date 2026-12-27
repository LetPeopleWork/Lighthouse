using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Application.ConnectionHealth
{
    [TestFixture]
    public class ConnectionHealthServiceTest
    {
        private const string UnreadableSecret = "encrypted-under-a-key-this-instance-no-longer-has";

        private ServicePortHarness harness = null!;

        private Mock<IConnectionReader> connectionReader = null!;

        private Mock<IWorkTrackingConnector> connector = null!;

        private List<WorkTrackingSystemConnection> stored = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            stored = [];
            connectionReader = new Mock<IConnectionReader>();
            connectionReader.Setup(reader => reader.All()).Returns(() => stored);
            connectionReader.Setup(reader => reader.Find(It.IsAny<int>())).Returns((int id) => stored.SingleOrDefault(connection => connection.Id == id));

            connector = new Mock<IWorkTrackingConnector>();
            connector.Setup(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>())).ReturnsAsync(ConnectionValidationResult.Success());
            var connectors = new Mock<IWorkTrackingConnectorFactory>();
            connectors.Setup(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);

            var cryptoService = new Mock<ICryptoService>();
            cryptoService.Setup(crypto => crypto.Read(UnreadableSecret)).Returns(new SecretReadResult(SecretState.Unreadable, null, "retired-key"));

            var settings = new Mock<IAppSettingService>();
            settings.Setup(s => s.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });
            settings.Setup(s => s.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });

            var credentials = new Mock<IOAuthCredentialReader>();
            credentials.Setup(reader => reader.AllByConnection()).Returns(new Dictionary<int, OAuthCredential>());

            harness = new ServicePortHarness(services =>
            {
                services.AddSingleton(connectionReader.Object);
                services.AddSingleton(connectors.Object);
                services.AddSingleton(cryptoService.Object);
                services.AddSingleton(credentials.Object);
                services.AddSingleton(new ConnectionHealthCadence(settings.Object));
                services.AddScoped<ConnectionHealthVerdictRepository>();
                services.AddScoped<IConnectionHealthQuery, ConnectionHealthQuery>();
                services.AddScoped<IConnectionHealthCheck, ConnectionHealthCheck>();
                services.AddScoped<IStaleConnectionHealthPass, StaleConnectionHealthPass>();
            });
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task TestingAConnectionTheReaderFindsRecordsAndAnswersItsHealth()
        {
            var connection = AConnectionStored("Jira Cloud");

            var answer = await TheCheckOf(harness.NewScope()).TestConnectionAsync(connection.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer?.State, Is.EqualTo(nameof(ConnectionHealthState.Healthy)));
                Assert.That(answer?.ConnectionName, Is.EqualTo("Jira Cloud"));
                Assert.That(TheVerdictStoredFor(connection)?.State, Is.EqualTo(ConnectionHealthState.Healthy));
            }
        }

        [Test]
        public async Task TestingAConnectionTheReaderDoesNotKnowAnswersNothingAndAsksNoTracker()
        {
            var answer = await TheCheckOf(harness.NewScope()).TestConnectionAsync(12345);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.Null);
                connector.Verify(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            }
        }

        [Test]
        public async Task ASecretThisInstanceCannotReadIsNamedAndNeverReachesTheTracker()
        {
            var connection = AConnectionStored("Jira Cloud", secretValue: UnreadableSecret);

            var answer = await TheCheckOf(harness.NewScope()).TestConnectionAsync(connection.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer?.State, Is.EqualTo(nameof(ConnectionHealthState.AuthenticationFailed)));
                Assert.That(answer?.Message, Does.Contain("ApiToken"));
                Assert.That(answer?.Message, Does.Contain("Enter it again").IgnoreCase);
                connector.Verify(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()), Times.Never);
            }
        }

        [Test]
        public async Task TheHealthReadListsEveryConnectionTheReaderReturnsAsUnknownUntilOneIsRecorded()
        {
            AConnectionStored("First");
            AConnectionStored("Second");

            var health = await TheQueryOf(harness.NewScope()).GetHealthAsync();

            Assert.That(health.Select(row => (row.ConnectionName, row.State)),
                Is.EqualTo(new[] { ("First", nameof(ConnectionHealthState.Unknown)), ("Second", nameof(ConnectionHealthState.Unknown)) }));
        }

        [Test]
        public async Task APassAsksEveryConnectionTheReaderReturnsThatHasNoAnswerYet()
        {
            var first = AConnectionStored("First");
            var second = AConnectionStored("Second");

            await ThePassOf(harness.NewScope()).RefreshStaleVerdictsAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(TheVerdictStoredFor(first)?.State, Is.EqualTo(ConnectionHealthState.Healthy));
                Assert.That(TheVerdictStoredFor(second)?.State, Is.EqualTo(ConnectionHealthState.Healthy));
                connector.Verify(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()), Times.Exactly(2));
            }
        }

        [TestCase(AuthenticationMethodKeys.AzureDevOpsOAuth, TestName = "An Azure DevOps connection nobody signed in to yet is shown as needing a sign-in")]
        [TestCase(AuthenticationMethodKeys.JiraOAuth, TestName = "A Jira connection nobody signed in to yet is shown as needing a sign-in")]
        public async Task AConnectionThatSignsInAndHasNoSignInIsShownAsNeedingOne(string method)
        {
            var connection = AConnectionStored("Payments", method: method);

            var shown = (await TheQueryOf(harness.NewScope()).GetHealthAsync()).Single(row => row.ConnectionId == connection.Id);

            Assert.That(shown.State, Is.EqualTo(nameof(ConnectionHealthState.AuthenticationFailed)), "WHAT: the health shows another state. WHY: a connection without its sign-in fetches nothing, and unknown says nobody has to act. HOW: show a missing sign-in like a lost one, for every method that signs in at the tracker.");
        }

        private static IConnectionHealthQuery TheQueryOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IConnectionHealthQuery>();

        private static IConnectionHealthCheck TheCheckOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IConnectionHealthCheck>();

        private static IStaleConnectionHealthPass ThePassOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IStaleConnectionHealthPass>();

        private WorkTrackingSystemConnection AConnectionStored(string name, string? secretValue = null, string method = "")
        {
            var connection = new WorkTrackingSystemConnection
            {
                Name = name,
                WorkTrackingSystem = method == AuthenticationMethodKeys.AzureDevOpsOAuth ? WorkTrackingSystems.AzureDevOps : WorkTrackingSystems.Jira,
                AuthenticationMethodKey = method,
            };
            if (secretValue != null)
            {
                connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "ApiToken", Value = secretValue, IsSecret = true });
            }

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.WorkTrackingSystemConnections.Add(connection);
            context.SaveChanges();
            stored.Add(connection);
            return connection;
        }

        private ConnectionHealthVerdict? TheVerdictStoredFor(WorkTrackingSystemConnection connection)
        {
            using var scope = harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().ConnectionHealthVerdicts
                .AsNoTracking()
                .SingleOrDefault(verdict => verdict.WorkTrackingSystemConnectionId == connection.Id);
        }
    }
}
