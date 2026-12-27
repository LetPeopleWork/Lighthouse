using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Background;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.AzureDevOps;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Net;
using System.Net.Sockets;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionHealth
{
    /// <summary>
    /// What an administrator reads about a connection, after a check, after a refresh, and after the pass that
    /// asks the connections nothing else has heard from.
    /// </summary>
    [TestFixture]
    public sealed class ConnectionHealthAtThePortTest
    {
        private static readonly DateTimeOffset TheInstantTheInstanceBelievesIn = new(2026, 9, 16, 9, 0, 0, TimeSpan.Zero);

        // Far past any threshold the refresh intervals can give, so that no scenario sits on the boundary.
        private static readonly TimeSpan LongerThanAnyThreshold = TimeSpan.FromHours(24);

        private FakeLighthouseClock theInstanceClock = null!;

        private Mock<IWorkTrackingConnector> connector = null!;

        private ServicePortHarness harness = null!;

        private int unitRefreshMinutes;

        private int featureRefreshMinutes;

        private int trackerCallsWhenWatchingBegan;

        [SetUp]
        public void Compose()
        {
            theInstanceClock = new FakeLighthouseClock(TheInstantTheInstanceBelievesIn);
            connector = new Mock<IWorkTrackingConnector>();
            unitRefreshMinutes = 60;
            featureRefreshMinutes = 60;
            trackerCallsWhenWatchingBegan = 0;

            var factory = new Mock<IWorkTrackingConnectorFactory>();
            factory.Setup(f => f.GetWorkTrackingConnector(It.IsAny<WorkTrackingSystems>())).Returns(connector.Object);
            harness = Instance(services => services.AddSingleton(factory.Object));
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task A_check_survives_the_refresh_that_follows_it()
        {
            var connection = GivenAConnection();
            GivenTheTrackerAnswersNormally();
            await WhenTheAdministratorTestsThatConnection(connection);
            await ThenThatConnectionReads(connection, "Healthy");

            await WhenARefreshOfThatConnectionSucceeds(connection);

            await ThenThatConnectionReads(connection, "Healthy");
            var observedAt = (await TheHealthRowFor(connection)).ObservedAt;
            Assert.That(observedAt, Is.Not.Null.And.GreaterThanOrEqualTo(TheInstantTheInstanceBelievesIn.UtcDateTime));
        }

        [Test]
        public async Task A_refresh_that_works_records_health_for_a_connection_nobody_checked()
        {
            var connection = GivenAConnection();
            GivenTheTrackerAnswersNormally();

            await WhenARefreshOfThatConnectionSucceeds(connection);

            await ThenThatConnectionReads(connection, "Healthy");
        }

        [Test]
        public async Task A_refresh_that_works_replaces_the_failure_before_it()
        {
            var connection = GivenAConnection();
            GivenTheTrackerRejectsTheCredential();
            await WhenARefreshOfThatConnectionFails(connection);
            await ThenThatConnectionReads(connection, "AuthenticationFailed");

            GivenTheTrackerAnswersNormally();
            await WhenARefreshOfThatConnectionSucceeds(connection);

            await ThenThatConnectionReads(connection, "Healthy");
        }

        // A delete followed by an insert reads the same, so only the identity of the stored row tells them apart.
        [Test]
        public async Task A_successful_refresh_updates_the_verdict_rather_than_deleting_it()
        {
            var connection = GivenAConnection();
            GivenTheTrackerAnswersNormally();
            await WhenTheAdministratorTestsThatConnection(connection);
            var theRowThatWasRecorded = TheStoredVerdictIdFor(connection);

            await WhenARefreshOfThatConnectionSucceeds(connection);

            Assert.That(TheStoredVerdictIdFor(connection), Is.EqualTo(theRowThatWasRecorded));
        }

        [Test]
        public async Task A_broken_oauth_grant_outlives_a_refresh_that_worked()
        {
            var connection = await GivenAnOAuthConnectionWhoseGrantIsBroken();
            GivenTheTrackerAnswersNormally();

            await WhenARefreshOfThatConnectionSucceeds(connection);

            await ThenThatConnectionReads(connection, "AuthenticationFailed");
        }

        [Test]
        public async Task An_instance_left_running_checks_a_connection_nobody_clicked()
        {
            var connection = GivenAConnection();
            GivenTheTrackerAnswersNormally();

            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            await ThenThatConnectionReads(connection, "Healthy");
        }

        [Test]
        public async Task A_connection_whose_answer_has_gone_stale_is_asked_again()
        {
            var connection = GivenAConnection();
            GivenTheTrackerAnswersNormally();
            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            GivenTheTrackerRejectsTheCredential();
            theInstanceClock.SetInstant(TheInstantTheInstanceBelievesIn.Add(LongerThanAnyThreshold));
            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            await ThenThatConnectionReads(connection, "AuthenticationFailed");
        }

        [Test]
        public async Task A_connection_answered_recently_is_left_alone()
        {
            GivenAConnection();
            GivenTheTrackerAnswersNormally();
            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            GivenTheTrackerIsWatchedFromNowOn();
            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            ThenTheTrackerWasNotAskedAgain();
        }

        [Test]
        public async Task A_connection_a_refresh_keeps_fresh_is_never_probed()
        {
            var connection = GivenAConnection();
            GivenTheTrackerAnswersNormally();
            await WhenARefreshOfThatConnectionSucceeds(connection);

            GivenTheTrackerIsWatchedFromNowOn();
            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            ThenTheTrackerWasNotAskedAgain();
            await ThenThatConnectionReads(connection, "Healthy");
        }

        // Three hours old is fresh against the six hour interval and stale against the one hour interval.
        [Test]
        public async Task An_answer_is_judged_against_the_longest_refresh_interval_not_the_shortest()
        {
            unitRefreshMinutes = 60;
            featureRefreshMinutes = 360;
            GivenAConnectionCheckedThisLongAgo(TimeSpan.FromHours(3));
            GivenTheTrackerIsWatchedFromNowOn();

            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            ThenTheTrackerWasNotAskedAgain();
        }

        [Test]
        public async Task Only_the_connection_that_has_gone_stale_is_asked()
        {
            var stale = GivenAConnectionCheckedThisLongAgo(TimeSpan.FromDays(30));

            // Not zero: both would then read "observed just now" whichever of them was asked.
            var fresh = GivenAConnectionCheckedThisLongAgo(TimeSpan.FromHours(1));
            GivenTheTrackerAnswersNormally();

            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            ThenTheTrackerWasAskedExactlyOnce();
            await ThenThatConnectionWasObservedThisLongAgo(stale, TimeSpan.Zero);
            await ThenThatConnectionWasObservedThisLongAgo(fresh, TimeSpan.FromHours(1));
        }

        [Test]
        public async Task Two_stale_connections_in_one_pass_both_end_up_answered()
        {
            var first = GivenAConnectionCheckedThisLongAgo(TimeSpan.FromDays(30));
            var second = GivenAConnectionCheckedThisLongAgo(TimeSpan.FromDays(30));
            GivenTheTrackerAnswersNormally();

            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            await ThenThatConnectionReads(first, "Healthy");
            await ThenThatConnectionReads(second, "Healthy");
            await ThenThatConnectionWasObservedThisLongAgo(second, TimeSpan.Zero);
        }

        [Test]
        public async Task A_probe_the_tracker_refuses_is_recorded_as_a_credential_problem()
        {
            var connection = GivenAConnection();
            GivenTheTrackerRejectsTheCredential();

            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            await ThenThatConnectionReads(connection, "AuthenticationFailed");
        }

        [Test]
        public async Task A_probe_that_cannot_reach_the_tracker_says_unreachable_rather_than_nothing()
        {
            var connection = GivenAConnection();
            GivenTheTrackerFailsWithoutSayingWhy();

            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            await ThenThatConnectionReads(connection, "Unreachable");
        }

        [Test]
        public async Task A_verdict_that_outlived_the_process_is_not_asked_again_at_startup()
        {
            GivenAConnectionCheckedThisLongAgo(TimeSpan.Zero);
            GivenTheTrackerIsWatchedFromNowOn();

            await WhenTheInstanceChecksWhatItHasNotHeardFrom();

            ThenTheTrackerWasNotAskedAgain();
        }

        // The claim is a conditional update in the database, so two replicas are two scopes on the same one.
        [Test]
        public async Task Two_replicas_that_both_find_a_connection_stale_ask_it_once()
        {
            var connection = GivenAConnection();
            GivenTheTrackerAnswersNormally();

            using var oneReplica = harness.NewScope();
            using var theOther = harness.NewScope();
            await Task.WhenAll(
                oneReplica.ServiceProvider.GetRequiredService<IStaleConnectionHealthPass>().RefreshStaleVerdictsAsync(CancellationToken.None),
                theOther.ServiceProvider.GetRequiredService<IStaleConnectionHealthPass>().RefreshStaleVerdictsAsync(CancellationToken.None));

            ThenTheTrackerWasAskedExactlyOnce();
            await ThenThatConnectionReads(connection, "Healthy");
        }

        [Test]
        public async Task Testing_an_azure_devops_connection_answers_a_verdict_rather_than_failing()
        {
            UseTheRealConnectors();
            var connection = GivenAnAzureDevOpsConnection(AnAddressOnThisMachineNothingListensAt());

            var answer = await WhenTheAdministratorTestsThatConnectionForReal(connection);

            Assert.That(answer, Is.Not.Null);
        }

        [Test]
        public async Task Testing_an_azure_devops_connection_with_no_url_answers_rather_than_throwing()
        {
            UseTheRealConnectors();
            var connection = GivenAnAzureDevOpsConnection(url: null);

            var answer = await WhenTheAdministratorTestsThatConnectionForReal(connection);

            Assert.That(answer, Is.Not.Null);
        }

        private ServicePortHarness Instance(Action<IServiceCollection> registerTheConnectors) => new(services =>
        {
            services.AddTrackerIntegration(new ConfigurationBuilder().Build());
            services.AddScoped<ConnectionHealthVerdictRepository>();
            services.AddSingleton<ILighthouseClock>(theInstanceClock);

            var settings = new Mock<IAppSettingService>();
            settings.Setup(s => s.GetTeamDataRefreshSettings()).Returns(() => new RefreshSettings { Interval = unitRefreshMinutes });
            settings.Setup(s => s.GetFeatureRefreshSettings()).Returns(() => new RefreshSettings { Interval = featureRefreshMinutes });
            services.AddSingleton(settings.Object);

            registerTheConnectors(services);
        });

        private void UseTheRealConnectors()
        {
            harness.Dispose();
            harness = Instance(services =>
            {
                services.AddSingleton(TimeProvider.System);
                services.AddSingleton(TestAuthStrategyFactory.CreateRealFactory(new FakeCryptoService()));
            });
        }

        private static string AnAddressOnThisMachineNothingListensAt()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            return $"https://{IPAddress.Loopback}:{port}/no-such-organisation";
        }

        private int GivenAConnection()
            => Stored(new WorkTrackingSystemConnection { Name = $"Connection {Guid.NewGuid():N}", WorkTrackingSystem = WorkTrackingSystems.Jira });

        private int GivenAnAzureDevOpsConnection(string? url)
        {
            var connection = new WorkTrackingSystemConnection
            {
                Name = $"Azure DevOps {Guid.NewGuid():N}",
                WorkTrackingSystem = WorkTrackingSystems.AzureDevOps,
                AuthenticationMethodKey = AuthenticationMethodKeys.AzureDevOpsPat,
            };

            if (url != null)
            {
                connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = AzureDevOpsWorkTrackingOptionNames.Url, Value = url });
            }

            connection.Options.Add(new WorkTrackingSystemConnectionOption
            {
                Key = AzureDevOpsWorkTrackingOptionNames.PersonalAccessToken,
                Value = "not-a-real-token",
                IsSecret = true,
            });

            return Stored(connection);
        }

        // Every connection carries an additional field: checking one must leave the rows it stores as they are.
        private int Stored(WorkTrackingSystemConnection connection)
        {
            connection.AdditionalFieldDefinitions.Add(new AdditionalFieldDefinition { DisplayName = "Story Points", Reference = "Custom.StoryPoints" });

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.Add(connection);
            context.SaveChanges();

            return connection.Id;
        }

        private async Task<int> GivenAnOAuthConnectionWhoseGrantIsBroken()
        {
            var connectionId = GivenAConnection();

            using var scope = harness.NewScope();
            var credentials = scope.ServiceProvider.GetRequiredService<IOAuthCredentialStore>();
            credentials.Add(new OAuthCredential
            {
                WorkTrackingSystemConnectionId = connectionId,
                AccessToken = "access",
                RefreshToken = "refresh",
                ExpiresAt = TheInstantTheInstanceBelievesIn.AddHours(1),
                Status = OAuthCredentialStatus.Disconnected,
                UpdatedAt = TheInstantTheInstanceBelievesIn,
            });
            await credentials.Save();

            return connectionId;
        }

        private int GivenAConnectionCheckedThisLongAgo(TimeSpan howLongAgo)
        {
            var connectionId = GivenAConnection();

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            context.ConnectionHealthVerdicts.Add(new ConnectionHealthVerdict
            {
                WorkTrackingSystemConnectionId = connectionId,
                State = ConnectionHealthState.Healthy,
                Code = string.Empty,
                Message = string.Empty,
                ObservedAt = theInstanceClock.Now.UtcDateTime - howLongAgo,
            });
            context.SaveChanges();

            return connectionId;
        }

        private void GivenTheTrackerAnswersNormally()
            => GivenTheTrackerAnswers(ConnectionValidationResult.Success());

        private void GivenTheTrackerRejectsTheCredential()
            => GivenTheTrackerAnswers(ConnectionValidationResult.Failure(
                "authentication_failed", "Authentication failed for Jira.", "Jira returned 401 Unauthorized."));

        private void GivenTheTrackerFailsWithoutSayingWhy()
            => GivenTheTrackerAnswers(ConnectionValidationResult.Failure(
                "validation_failed", "Could not validate the connection with the provided settings.", "Something went wrong"));

        private void GivenTheTrackerAnswers(ConnectionValidationResult answer)
            => connector.Setup(c => c.ValidateConnection(It.IsAny<WorkTrackingSystemConnection>())).ReturnsAsync(answer);

        private void GivenTheTrackerIsWatchedFromNowOn() => trackerCallsWhenWatchingBegan = TimesTheTrackerWasAsked();

        private async Task WhenTheAdministratorTestsThatConnection(int connectionId)
            => Assert.That(await WhenTheAdministratorTestsThatConnectionForReal(connectionId), Is.Not.Null);

        private async Task<ConnectionHealthDto?> WhenTheAdministratorTestsThatConnectionForReal(int connectionId)
        {
            using var scope = harness.NewScope();

            return await scope.ServiceProvider.GetRequiredService<IConnectionHealthCheck>().TestConnectionAsync(connectionId);
        }

        private Task WhenARefreshOfThatConnectionSucceeds(int connectionId)
            => WhenARefreshReports(connectionId, (check, connection) => check.RecordRefreshSucceededAsync(connection));

        private Task WhenARefreshOfThatConnectionFails(int connectionId)
            => WhenARefreshReports(connectionId, (check, connection) => check.RecordRefreshFailedAsync(connection));

        // A refresh hands over the connection it read itself, on a scope that is not the one recording.
        private async Task WhenARefreshReports(int connectionId, Func<IConnectionHealthCheck, WorkTrackingSystemConnection, Task> report)
        {
            using var theRefresh = harness.NewScope();
            var connection = theRefresh.ServiceProvider.GetRequiredService<IConnectionReader>().Find(connectionId)!;

            using var theRecording = harness.NewScope();
            await report(theRecording.ServiceProvider.GetRequiredService<IConnectionHealthCheck>(), connection);
        }

        private async Task WhenTheInstanceChecksWhatItHasNotHeardFrom()
        {
            using var scope = harness.NewScope();

            await scope.ServiceProvider.GetRequiredService<ConnectionHealthProber>()
                .CheckWhatHasNotBeenHeardFromAsync(CancellationToken.None);
        }

        private async Task<ConnectionHealthDto> TheHealthRowFor(int connectionId)
        {
            using var scope = harness.NewScope();
            var rows = await scope.ServiceProvider.GetRequiredService<IConnectionHealthQuery>().GetHealthAsync();

            return rows.Single(row => row.ConnectionId == connectionId);
        }

        private async Task ThenThatConnectionReads(int connectionId, string state)
        {
            var row = await TheHealthRowFor(connectionId);

            Assert.That(row.State, Is.EqualTo(state), $"The row said: {row}");
        }

        private async Task ThenThatConnectionWasObservedThisLongAgo(int connectionId, TimeSpan howLongAgo)
        {
            var row = await TheHealthRowFor(connectionId);

            Assert.That(row.ObservedAt, Is.EqualTo(theInstanceClock.Now.UtcDateTime - howLongAgo).Within(TimeSpan.FromSeconds(1)),
                $"The row said: {row}");
        }

        private int TheStoredVerdictIdFor(int connectionId)
        {
            using var scope = harness.NewScope();

            return scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().ConnectionHealthVerdicts
                .AsNoTracking()
                .Single(verdict => verdict.WorkTrackingSystemConnectionId == connectionId)
                .Id;
        }

        private void ThenTheTrackerWasNotAskedAgain()
            => Assert.That(TimesTheTrackerWasAsked(), Is.EqualTo(trackerCallsWhenWatchingBegan), "An answer that is still fresh is not asked for again.");

        private void ThenTheTrackerWasAskedExactlyOnce()
            => Assert.That(TimesTheTrackerWasAsked(), Is.EqualTo(1));

        private int TimesTheTrackerWasAsked()
            => connector.Invocations.Count(invocation => invocation.Method.Name == nameof(IWorkTrackingConnector.ValidateConnection));
    }
}
