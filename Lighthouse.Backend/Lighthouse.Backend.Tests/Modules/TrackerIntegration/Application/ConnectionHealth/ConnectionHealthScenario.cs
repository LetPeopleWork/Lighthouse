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
    /// <summary>
    /// Connections stored in a database of the scenario's own, with the showing, the checking and the pass
    /// built over the same doubles.
    /// </summary>
    public abstract class ConnectionHealthScenario
    {
        protected const string UnreadableSecret = "encrypted-under-a-key-this-instance-no-longer-has";

        protected ServicePortHarness Harness { get; private set; } = null!;

        protected Mock<IWorkTrackingConnector> Connector { get; private set; } = null!;

        private List<WorkTrackingSystemConnection> stored = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            stored = [];
            var connectionReader = new Mock<IConnectionReader>();
            connectionReader.Setup(reader => reader.All()).Returns(() => stored);
            connectionReader.Setup(reader => reader.Find(It.IsAny<int>())).Returns((int id) => stored.SingleOrDefault(connection => connection.Id == id));

            Connector = new Mock<IWorkTrackingConnector>();
            Connector.Setup(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>())).ReturnsAsync(ConnectionValidationResult.Success());
            var connectors = new Mock<IWorkTrackingConnectorFactory>();
            connectors.Setup(factory => factory.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(Connector.Object);

            var cryptoService = new Mock<ICryptoService>();
            cryptoService.Setup(crypto => crypto.Read(UnreadableSecret)).Returns(new SecretReadResult(SecretState.Unreadable, null, "retired-key"));

            var settings = new Mock<IAppSettingService>();
            settings.Setup(s => s.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });
            settings.Setup(s => s.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });

            var credentials = new Mock<IOAuthCredentialReader>();
            credentials.Setup(reader => reader.AllByConnection()).Returns(new Dictionary<int, OAuthCredential>());

            Harness = new ServicePortHarness(services =>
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
        public void RemoveTheScenariosDatabase() => Harness.Dispose();

        protected static IConnectionHealthQuery TheQueryOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IConnectionHealthQuery>();

        protected static IConnectionHealthCheck TheCheckOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IConnectionHealthCheck>();

        protected static IStaleConnectionHealthPass ThePassOf(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IStaleConnectionHealthPass>();

        protected WorkTrackingSystemConnection AConnectionStored(string name, string? secretValue = null, string method = "")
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

            using var scope = Harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.WorkTrackingSystemConnections.Add(connection);
            context.SaveChanges();
            stored.Add(connection);
            return connection;
        }

        protected ConnectionHealthVerdict? TheVerdictStoredFor(WorkTrackingSystemConnection connection)
        {
            using var scope = Harness.NewScope();
            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().ConnectionHealthVerdicts
                .AsNoTracking()
                .SingleOrDefault(verdict => verdict.WorkTrackingSystemConnectionId == connection.Id);
        }
    }
}
