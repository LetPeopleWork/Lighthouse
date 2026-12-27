using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Background;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using System.Collections.Concurrent;
using System.Data.Common;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionHealth
{
    /// <summary>
    /// One pass asks two connections how they are, and the first of them fails. Whatever goes wrong with it,
    /// the second is still asked and recorded.
    /// </summary>
    [TestFixture]
    public sealed class OneConnectionThatFailsDoesNotStopTheOthersTest
    {
        private const string FailingName = "Alpha tracker";

        private const string WorkingName = "Beta tracker";

        private readonly List<int> asked = [];

        private Mock<IWorkTrackingConnector> connector = null!;

        private FirstClaimRefused claims = null!;

        private WarningsHeard warnings = null!;

        private ServicePortHarness harness = null!;

        private int failing;

        private int working;

        [SetUp]
        public void Compose()
        {
            asked.Clear();
            claims = new FirstClaimRefused();
            warnings = new WarningsHeard();
            connector = new Mock<IWorkTrackingConnector>();
            connector
                .Setup(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>()))
                .Callback<WorkTrackingSystemConnection>(connection => asked.Add(connection.Id))
                .ReturnsAsync(ConnectionValidationResult.Success());

            harness = new ServicePortHarness(Register);

            failing = GivenAConnection(FailingName);
            working = GivenAConnection(WorkingName);
        }

        [TearDown]
        public void Dispose()
        {
            harness.Dispose();
            warnings.Dispose();
        }

        [Test]
        public async Task A_tracker_that_throws_for_one_connection_leaves_the_next_one_checked()
        {
            connector
                .Setup(c => c.ValidateConnection(It.Is<WorkTrackingSystemConnection>(connection => connection.Id == failing)))
                .ThrowsAsync(new ArgumentException("Key Url not found in Work Tracking Options"));

            await WhenThePassRuns(CancellationToken.None);

            ThenOnlyTheSecondConnectionHasAnAnswer();
        }

        [Test]
        public async Task A_claim_that_fails_for_one_connection_leaves_the_next_one_checked()
        {
            claims.RefuseTheNextClaim();

            await WhenThePassRuns(CancellationToken.None);

            ThenOnlyTheSecondConnectionHasAnAnswer();
        }

        [Test]
        public async Task An_answer_that_cannot_be_stored_for_one_connection_leaves_the_next_one_checked()
        {
            GivenTheDatabaseRefusesToStoreAnAnswerFor(failing);

            await WhenThePassRuns(CancellationToken.None);

            ThenOnlyTheSecondConnectionHasAnAnswer();
        }

        [Test]
        public async Task A_pass_started_while_the_application_stops_asks_nothing_and_reports_nothing()
        {
            using var stopping = new CancellationTokenSource();
            await stopping.CancelAsync();

            await WhenThePassRuns(stopping.Token);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asked, Is.Empty, "No tracker may be asked while the application stops.");
                Assert.That(warnings.Heard, Is.Empty, "Stopping is not a connection that failed, so no warning may name one.");
                Assert.That(StateOf(failing), Is.EqualTo(ConnectionHealthState.Unknown));
                Assert.That(StateOf(working), Is.EqualTo(ConnectionHealthState.Unknown));
            }
        }

        private async Task WhenThePassRuns(CancellationToken cancellationToken)
        {
            using var scope = harness.NewScope();

            await scope.ServiceProvider.GetRequiredService<ConnectionHealthProber>()
                .CheckWhatHasNotBeenHeardFromAsync(cancellationToken);
        }

        private void ThenOnlyTheSecondConnectionHasAnAnswer()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(StateOf(working), Is.EqualTo(ConnectionHealthState.Healthy),
                    "The connection behind the failing one must still be checked and recorded.");
                Assert.That(StateOf(failing), Is.EqualTo(ConnectionHealthState.Unknown),
                    "A check that did not finish must not leave an answer behind.");
                Assert.That(warnings.Heard, Has.Count.EqualTo(1).And.All.Contains(FailingName),
                    $"An operator needs exactly one warning, naming the connection that could not be checked. Heard: {string.Join(" | ", warnings.Heard)}");
            }
        }

        private void Register(IServiceCollection services)
        {
            services.AddTrackerIntegration(new ConfigurationBuilder().Build());
            services.AddScoped<ConnectionHealthVerdictRepository>();

            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(f => f.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(() => connector.Object);
            services.AddSingleton(factory.Object);

            var settings = new Mock<IAppSettingService>();
            settings.Setup(s => s.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });
            settings.Setup(s => s.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });
            services.AddSingleton(settings.Object);

            services.AddLogging(logging => logging.AddProvider(warnings));
            services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(claims));
        }

        private int GivenAConnection(string name)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemConnection
            {
                Name = name,
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud,
            };
            context.Add(connection);
            context.SaveChanges();

            return connection.Id;
        }

        private void GivenTheDatabaseRefusesToStoreAnAnswerFor(int connectionId)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            // Claiming only moves the observed moment; storing the answer is what changes the state.
#pragma warning disable EF1003 // the only value put into the statement is the number this test just created
            context.Database.ExecuteSqlRaw(
                "CREATE TRIGGER RefuseTheAnswer BEFORE UPDATE ON ConnectionHealthVerdicts "
                + $"WHEN OLD.WorkTrackingSystemConnectionId = {connectionId} AND NEW.State <> OLD.State "
                + "BEGIN SELECT RAISE(ABORT, 'the answer cannot be stored'); END;");
#pragma warning restore EF1003
        }

        private ConnectionHealthState StateOf(int connectionId)
        {
            using var scope = harness.NewScope();

            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().ConnectionHealthVerdicts
                .Where(verdict => verdict.WorkTrackingSystemConnectionId == connectionId)
                .Select(verdict => verdict.State)
                .ToList()
                .SingleOrDefault(ConnectionHealthState.Unknown);
        }

        private sealed class FirstClaimRefused : DbCommandInterceptor
        {
            private bool refuseTheNextClaim;

            public void RefuseTheNextClaim() => refuseTheNextClaim = true;

            public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
            {
                if (refuseTheNextClaim && command.CommandText.StartsWith("UPDATE \"ConnectionHealthVerdicts\"", StringComparison.Ordinal))
                {
                    refuseTheNextClaim = false;
                    throw new InvalidOperationException("the claim cannot be taken");
                }

                return ValueTask.FromResult(result);
            }
        }

        private sealed class WarningsHeard : ILoggerProvider, ILogger
        {
            private readonly ConcurrentQueue<string> heard = new();

            public IReadOnlyCollection<string> Heard => [.. heard];

            // The database library warns about the model the first time it is built, which is not something an operator is told about a connection.
            public ILogger CreateLogger(string categoryName)
                => categoryName.StartsWith("Microsoft.", StringComparison.Ordinal) ? NullLogger.Instance : this;

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (logLevel == LogLevel.Warning)
                {
                    heard.Enqueue(formatter(state, exception));
                }
            }

            public void Dispose()
            {
            }
        }
    }
}
