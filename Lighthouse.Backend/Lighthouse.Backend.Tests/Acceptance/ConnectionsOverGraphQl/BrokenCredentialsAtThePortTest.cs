using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// What a test of a connection and a refresh record about a credential that does not work, and what an administrator then
    /// reads. Driven through the health check and the health query with no web host; the tracker is a stand-in.
    /// </summary>
    [TestFixture]
    public sealed class BrokenCredentialsAtThePortTest : ConnectionsWithAStandInTracker
    {
        private const int TheConnection = 1;
        private const string SecretField = "ApiToken";
        private const string Rejected = "authentication_failed";

        [SetUp]
        public Task GivenATrackerThatIsAStandIn() => GivenConnectionsCanBeChanged(services =>
        {
            services.AddScoped<ConnectionHealthVerdictRepository>();
            services.AddSingleton<ICryptoService, OneKeyWasLost>();
        });

        // A tracker refuses a secret that cannot be read just as it refuses an expired one.
        [Test]
        public async Task A_secret_that_cannot_be_read_is_never_offered_to_the_tracker_and_the_field_to_enter_again_is_named()
        {
            await GivenConnections(AConnection(TheConnection, "Alpha", WorkTrackingSystems.Jira, "jira.cloud", Secret(SecretField, Unreadable + "token")));

            await WhenTested();

            var told = await TheHealthOfTheConnection();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(told.State, Is.EqualTo("AuthenticationFailed"), $"The row said: {told}");
                Assert.That(told.Message, Does.Contain(SecretField).And.Contain("Enter it again"), "A connection can hold several secrets, so the one to enter again is named.");
                Assert.That(told.Message, Does.Not.Contain("Jira"), "The tracker was never asked, so it is not blamed.");
                Assert.That(TheTracker.Questions, Is.Empty);
            }
        }

        [Test]
        public async Task A_connection_that_fails_twice_says_why_it_failed_the_second_time()
        {
            await GivenConnections(AConnection(TheConnection, "Alpha", WorkTrackingSystems.Jira, "jira.cloud"));

            GivenTheTrackerAnswers("validation_failed");
            await WhenARefreshFails();
            var first = await TheHealthOfTheConnection();
            GivenTheTrackerAnswers(Rejected);
            await WhenARefreshFails();
            var second = await TheHealthOfTheConnection();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(first.State, Is.EqualTo("Unreachable"), "A tracker that cannot say why is not read as a refused credential.");
                Assert.That(second.State, Is.EqualTo("AuthenticationFailed"), $"The row said: {second}");
            }
        }

        [Test]
        public async Task Testing_a_connection_whose_stored_grant_is_broken_still_says_to_reconnect()
        {
            await GivenAConnectionThatSignsIn(OAuthCredentialStatus.Disconnected);

            var answered = await WhenTested();

            var listed = await TheHealthOfTheConnection();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(answered?.State, Is.EqualTo("AuthenticationFailed"), "The test answers what the list says, not only what the tracker said.");
                Assert.That(listed.State, Is.EqualTo("AuthenticationFailed"));
                Assert.That(listed.Message, Does.Contain("Reconnect"));
            }
        }

        [Test]
        public async Task A_refresh_the_tracker_rejects_outranks_a_stored_grant_that_is_still_valid()
        {
            await GivenAConnectionThatSignsIn(OAuthCredentialStatus.Valid);
            GivenTheTrackerAnswers(Rejected);

            await WhenARefreshFails();

            var told = await TheHealthOfTheConnection();
            Assert.That(told.State, Is.EqualTo("AuthenticationFailed"), $"The row said: {told}");
        }

        private async Task GivenAConnectionThatSignsIn(OAuthCredentialStatus status)
        {
            await GivenConnections(AConnection(TheConnection, "Alpha", WorkTrackingSystems.Jira, "jira.oauth"));
            await GivenASignIn(TheConnection, status, default, "made-up");
        }

        private void GivenTheTrackerAnswers(string code)
            => TheTracker.Answers = _ => Task.FromResult(ConnectionValidationResult.Failure(code, "The tracker said no."));

        private async Task<ConnectionHealthDto?> WhenTested()
        {
            using var scope = TheHarness.NewScope();

            return await scope.ServiceProvider.GetRequiredService<IConnectionHealthCheck>().TestConnectionAsync(TheConnection);
        }

        // A refresh hands over the connection it read itself, on a scope that is not the one recording.
        private async Task WhenARefreshFails()
        {
            using var theRefresh = TheHarness.NewScope();
            var connection = theRefresh.ServiceProvider.GetRequiredService<IConnectionReader>().Find(TheConnection)!;

            using var theRecording = TheHarness.NewScope();
            await theRecording.ServiceProvider.GetRequiredService<IConnectionHealthCheck>().RecordRefreshFailedAsync(connection);
        }

        private async Task<ConnectionHealthDto> TheHealthOfTheConnection()
        {
            using var scope = TheHarness.NewScope();
            var rows = await scope.ServiceProvider.GetRequiredService<IConnectionHealthQuery>().GetHealthAsync();

            return rows.Single(row => row.ConnectionId == TheConnection);
        }

        private sealed class OneKeyWasLost : FakeCryptoService, ICryptoService
        {
            SecretReadResult ICryptoService.Read(string storedValue)
                => storedValue.StartsWith(Unreadable, StringComparison.Ordinal)
                    ? new SecretReadResult(SecretState.Unreadable, null, null)
                    : new SecretReadResult(SecretState.LegacyPlaintext, storedValue, null);
        }
    }
}
