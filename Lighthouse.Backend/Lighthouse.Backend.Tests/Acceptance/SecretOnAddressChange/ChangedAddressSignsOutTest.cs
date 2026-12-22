using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.Encryption;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Connections;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Jira;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.SecretOnAddressChange
{
    /// <summary>
    /// A sign-in belongs to the address it was made for. Saving a connection at another address signs it out in the same
    /// save, and until someone signs in again nothing is asked of the new address. Driven on a real database with the
    /// product's own sign-in, Jira connector and health check; only the answers of Jira and Atlassian are made up.
    /// </summary>
    [TestFixture]
    public class ChangedAddressSignsOutTest
    {
        private const string FormerAddress = "https://payments.atlassian.net";

        private const string StoredClientSecret = "client-secret-of-the-app";

        private const int AnHour = 3600;

        private const int AMinute = 60;

        private static readonly CryptoService Crypto = new(
            new EncryptionKeyRingHolder(new EncryptionKeyRing(new EncryptionKey("key-this-installation", Enumerable.Repeat((byte)7, 32).ToArray()))),
            NullLogger<CryptoService>.Instance);

        // The connector remembers for as long as the process runs which site an address belongs to, so an address used
        // by two scenarios would be looked up in only one of them.
        private string newAddress = null!;

        private JiraThatRemembersWhatItWasAsked jira = null!;

        private AtlassianThatHandsOutTokens atlassian = null!;

        private ServicePortHarness harness = null!;

        public enum TheConnection
        {
            SignsInWithAnotherAddress,
            SignsInWithItsAddressRemoved,
            UsesATokenSinceASignInWithAnotherAddress,
        }

        public enum WhyNothingIsStored
        {
            TheTokenIsMissing,
            SomeoneElseSavedMeanwhile,
        }

        public enum WhatIsTried
        {
            FetchingWorkItems,
            TestingTheConnection,
        }

        [SetUp]
        public void GiveTheScenarioItsOwnDatabaseAndTracker()
        {
            newAddress = $"https://billing-{Guid.NewGuid():N}.atlassian.net";
            jira = new JiraThatRemembersWhatItWasAsked();
            atlassian = new AtlassianThatHandsOutTokens();
            harness = UnitPorts.NewHarness(RegisterTheConnectionPorts);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase()
        {
            harness.Dispose();
            jira.Dispose();
            atlassian.Dispose();
        }

        [TestCase(TheConnection.SignsInWithAnotherAddress, TestName = "A new address signs the connection out")]
        [TestCase(TheConnection.SignsInWithItsAddressRemoved, TestName = "Removing the address signs the connection out")]
        [TestCase(TheConnection.UsesATokenSinceASignInWithAnotherAddress, TestName = "A new address removes the sign-in a connection still holds after it was switched to a token")]
        public async Task A_save_that_changes_the_address_is_stored_and_removes_the_sign_in(TheConnection which)
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();
            if (which == TheConnection.UsesATokenSinceASignInWithAnotherAddress)
            {
                await Save(connectionId, connection => SwitchToAToken(connection, "token-for-payments"));
            }

            var outcome = await Save(connectionId, connection => ChangeTheAddress(connection, which));

            var removed = which == TheConnection.SignsInWithItsAddressRemoved;
            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome.Refused, Is.False, "WHAT: the save was refused. WHY: nothing is missing: a sign-in cannot be typed, and the token came with the address. HOW: accept it.");
            Assert.That(await SignIn(connectionId), Is.Null, "WHAT: the sign-in is still stored. WHY: it was made for the former address and must not follow the connection, whichever method the connection uses now. HOW: remove it in the save that changes the address.");
            Assert.That(await StoredOption(connectionId, JiraWorkTrackingOptionNames.Url), Is.EqualTo(removed ? null : newAddress), "WHAT: the address was not stored as sent. WHY: that is the save. HOW: store it.");
            Assert.That(await StoredOption(connectionId, OAuthWorkTrackingOptionNames.ClientSecret), Is.EqualTo(removed ? null : StoredClientSecret), "WHAT: the client secret was lost. WHY: it never goes to the tracker's address, so the admin does not enter it again to sign in. HOW: keep it as sent.");
        }

        [Test]
        public async Task A_new_name_and_the_same_address_written_as_a_page_of_the_site_keep_the_sign_in()
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();

            await Save(connectionId, connection =>
            {
                connection.Name = "Payments (renamed)";
                Set(connection, JiraWorkTrackingOptionNames.Url, $"{FormerAddress}/jira/");
            });

            Assert.That((await SignIn(connectionId))?.Status, Is.EqualTo(OAuthCredentialStatus.Valid), "WHAT: the connection was signed out. WHY: its address stays, so nobody has to sign in again. HOW: remove the sign-in only when the address changed.");
        }

        [TestCase(WhyNothingIsStored.TheTokenIsMissing, TestName = "A save refused for its missing token keeps the sign-in")]
        [TestCase(WhyNothingIsStored.SomeoneElseSavedMeanwhile, TestName = "A save that comes after someone else's keeps the sign-in")]
        public async Task A_save_that_is_not_stored_keeps_the_sign_in(WhyNothingIsStored why)
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();
            using var scope = harness.NewScope();
            var save = await Open(scope, connectionId);
            Set(save.Connection, JiraWorkTrackingOptionNames.Url, newAddress);
            if (why == WhyNothingIsStored.TheTokenIsMissing)
            {
                SwitchToAToken(save.Connection, string.Empty);
            }
            else
            {
                await Save(connectionId, connection => connection.Name = "Named by someone else");
            }

            await CommitWhateverComesOfIt(scope, save);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(await StoredOption(connectionId, JiraWorkTrackingOptionNames.Url), Is.EqualTo(FormerAddress), "WHAT: the address was stored. WHY: this scenario is about a save that is not. HOW: refuse it.");
            Assert.That((await SignIn(connectionId))?.Status, Is.EqualTo(OAuthCredentialStatus.Valid), "WHAT: the connection was signed out by a save that was not stored. WHY: it is still at its address and must keep working there. HOW: remove the sign-in only together with storing the address.");
        }

        [Test]
        public async Task A_new_address_is_not_stored_when_the_sign_in_cannot_be_removed()
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();
            await GivenTheDatabaseRefusesToRemoveASignIn();
            using var scope = harness.NewScope();
            var save = await Open(scope, connectionId);
            Set(save.Connection, JiraWorkTrackingOptionNames.Url, newAddress);

            await CommitWhateverComesOfIt(scope, save);

            Assert.That(await StoredOption(connectionId, JiraWorkTrackingOptionNames.Url), Is.EqualTo(FormerAddress), "WHAT: the new address is stored beside the sign-in of the former one. WHY: a save that stops halfway would leave the two together. HOW: store the address and remove the sign-in in one save, so that both happen or neither.");
        }

        [Test]
        public async Task A_token_renewal_that_ends_after_the_address_changed_does_not_bring_the_sign_in_back()
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress(tokenLifetimeInSeconds: AMinute);
            var renewal = StartARenewal(connectionId);
            await atlassian.ARenewalWasAsked;

            await Save(connectionId, connection => Set(connection, JiraWorkTrackingOptionNames.Url, newAddress));
            atlassian.AnswerTheRenewal();
            await renewal;

            Assert.That(await SignIn(connectionId), Is.Null, "WHAT: a sign-in is stored again. WHY: the renewal began at the former address, and its tokens would now be used at the new one. HOW: remove the stored sign-in instead of emptying it, so that a renewal finds nothing to update.");
        }

        [TestCase(TestName = "Checking a new address of a connection that signs in is refused with \"The address changed. Sign in again.\" and nothing is asked of it")]
        public async Task A_check_at_a_new_address_asks_for_a_sign_in()
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();
            var proposed = AConnectionThatSignsIn(newAddress, clientSecret: string.Empty);
            proposed.Id = connectionId;

            using var scope = harness.NewScope();
            var answer = await scope.ServiceProvider.GetRequiredService<IConnectionValidationService>().Validate(proposed);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(jira.Requests, Is.Empty, "WHAT: the new address was asked. WHY: the stored sign-in was made for the former one. HOW: refuse the check before asking the tracker.");
            Assert.That((answer.IsValid, answer.Code, answer.Message), Is.EqualTo((false, "sign_in_required", "The address changed. Sign in again.")), "WHAT: the check answered otherwise. WHY: the admin must learn that there is nothing to type and what to do instead. HOW: answer the agreed code and text.");
        }

        [TestCase(WhatIsTried.FetchingWorkItems, TestName = "Fetching work items asks nothing of a new address before someone signed in again, not even which site it is")]
        [TestCase(WhatIsTried.TestingTheConnection, TestName = "Testing the connection asks nothing of a new address before someone signed in again, not even which site it is")]
        public async Task Nothing_is_asked_of_a_new_address_before_someone_signed_in_again(WhatIsTried what)
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();
            await Save(connectionId, connection => Set(connection, JiraWorkTrackingOptionNames.Url, newAddress));

            using var _ = Assert.EnterMultipleScope();
            if (what == WhatIsTried.FetchingWorkItems)
            {
                await Assert.ThatAsync(() => FetchTheWorkItems(connectionId), Throws.Exception, "WHAT: a fetch without a sign-in ended as if it had read the work items. WHY: an update that read nothing must not pass for one that found nothing. HOW: stop it at the missing sign-in.");
            }
            else
            {
                await TestTheConnection(connectionId);
            }

            Assert.That(jira.Requests, Is.Empty, "WHAT: Jira was asked although nobody signed in at the new address. WHY: nothing is fetched from it until someone does. HOW: read the sign-in before the first request, also before looking up which site the address is.");
        }

        [TestCase(TestName = "After a new address the connection list asks for a sign-in and the health says \"The authorisation for 'Payments' is no longer valid. Reconnect it to restore access.\"")]
        public async Task A_connection_at_a_new_address_is_listed_and_shown_as_needing_a_sign_in()
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();
            await GivenTheConnectionWasTestedAndIsHealthy(connectionId);

            await Save(connectionId, connection => Set(connection, JiraWorkTrackingOptionNames.Url, newAddress));

            var health = await TheHealthShown(connectionId);
            using var _ = Assert.EnterMultipleScope();
            Assert.That(TheConnectionAsListed(connectionId).RequiresReconnect, Is.True, "WHAT: the list does not ask for a sign-in. WHY: the settings page offers the sign-in from it. HOW: a connection that signs in and has no stored sign-in needs one.");
            Assert.That((health.State, health.Message), Is.EqualTo((nameof(ConnectionHealthState.AuthenticationFailed), "The authorisation for 'Payments' is no longer valid. Reconnect it to restore access.")), "WHAT: the health shows something else. WHY: the last test was at the former address, and a connection that fetches nothing is not healthy. HOW: show a missing sign-in like a lost one, also over an earlier healthy answer.");
        }

        [Test]
        public async Task After_signing_in_again_the_new_address_is_fetched_with_the_new_sign_in_only()
        {
            var connectionId = await GivenAConnectionSignedInAtTheFormerAddress();
            await Save(connectionId, connection => Set(connection, JiraWorkTrackingOptionNames.Url, newAddress));
            await SignInAtAtlassian(connectionId);

            await FetchTheWorkItems(connectionId);
            await TestTheConnection(connectionId);

            var health = await TheHealthShown(connectionId);
            using var _ = Assert.EnterMultipleScope();
            Assert.That(jira.Requests.Select(request => request.Url), Has.Member($"{newAddress}/_edge/tenant_info").And.None.StartsWith(FormerAddress), "WHAT: the wrong site was asked. WHY: the connection moved. HOW: look up the site of the stored address.");
            Assert.That(jira.Requests.Select(request => request.Token).OfType<string>().Distinct(), Is.EqualTo(new[] { AtlassianThatHandsOutTokens.TokenNumber(2) }), "WHAT: other tokens were sent than the one of the new sign-in. WHY: the first one was given for the former address. HOW: use the sign-in stored now.");
            Assert.That(TheConnectionAsListed(connectionId).RequiresReconnect, Is.False, "WHAT: the list still asks for a sign-in. WHY: there is one. HOW: ask only while none is stored or it was lost.");
            Assert.That(health.State, Is.EqualTo(nameof(ConnectionHealthState.Healthy)), $"WHAT: the health shows {health.State}: {health.Message}. WHY: the connection works again. HOW: show the last answer of the tracker once a sign-in is stored.");
        }

        private static void Set(WorkTrackingSystemConnection connection, string option, string value)
            => connection.Options.Single(candidate => candidate.Key == option).Value = value;

        private static void SwitchToAToken(WorkTrackingSystemConnection connection, string token)
        {
            connection.AuthenticationMethodKey = AuthenticationMethodKeys.JiraCloud;
            connection.Options.Add(new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.ApiToken, Value = token, IsSecret = true });
        }

        private static WorkTrackingSystemConnection AConnectionThatSignsIn(string address, string clientSecret)
        {
            var connection = new WorkTrackingSystemConnection { Name = "Payments", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = AuthenticationMethodKeys.JiraOAuth };
            connection.Options.AddRange([
                new WorkTrackingSystemConnectionOption { Key = JiraWorkTrackingOptionNames.Url, Value = address },
                new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientId, Value = "lighthouse-app" },
                new WorkTrackingSystemConnectionOption { Key = OAuthWorkTrackingOptionNames.ClientSecret, Value = clientSecret, IsSecret = true },
            ]);
            return connection;
        }

        private static async Task<ConnectionSaveHandle> Open(IServiceScope scope, int connectionId)
            => (await scope.ServiceProvider.GetRequiredService<IConnectionSaveService>().Open(connectionId, CancellationToken.None))!;

        private static Task<ConnectionSaveOutcome> Commit(IServiceScope scope, ConnectionSaveHandle save)
            => scope.ServiceProvider.GetRequiredService<IConnectionSaveService>().Commit(save, concurrencyToken: null, startUpdates: false, CancellationToken.None);

        // For the scenarios about what is stored afterwards, however the save says that it was not.
        private static async Task CommitWhateverComesOfIt(IServiceScope scope, ConnectionSaveHandle save)
        {
            try
            {
                await Commit(scope, save);
            }
            catch (DbUpdateException)
            {
                // The database refused the save.
            }
        }

        private void ChangeTheAddress(WorkTrackingSystemConnection connection, TheConnection which)
        {
            if (which == TheConnection.SignsInWithItsAddressRemoved)
            {
                connection.Options.Clear();
                return;
            }

            Set(connection, JiraWorkTrackingOptionNames.Url, newAddress);
            if (which == TheConnection.UsesATokenSinceASignInWithAnotherAddress)
            {
                Set(connection, JiraWorkTrackingOptionNames.ApiToken, "token-for-billing");
            }
        }

        private async Task<int> GivenAConnectionSignedInAtTheFormerAddress(int tokenLifetimeInSeconds = AnHour)
        {
            var connection = AConnectionThatSignsIn(FormerAddress, StoredClientSecret);
            await UnitPorts.Stored(harness, context => context.WorkTrackingSystemConnections.Add(connection));
            await SignInAtAtlassian(connection.Id, tokenLifetimeInSeconds);
            return connection.Id;
        }

        private async Task GivenTheConnectionWasTestedAndIsHealthy(int connectionId)
        {
            await TestTheConnection(connectionId);
            Assert.That((await TheHealthShown(connectionId)).State, Is.EqualTo(nameof(ConnectionHealthState.Healthy)), "The scenario starts from a connection that was healthy at its former address.");
        }

        private async Task GivenTheDatabaseRefusesToRemoveASignIn()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Database.ExecuteSqlRawAsync(
                """CREATE TRIGGER "KeepEverySignIn" BEFORE DELETE ON "OAuthCredentials" BEGIN SELECT RAISE(ABORT, 'a sign-in cannot be removed now'); END;""");
        }

        // By the time Atlassian is asked, the renewal has read the stored sign-in; it ends once Atlassian may answer.
        private async Task StartARenewal(int connectionId)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IOAuthService>().EnsureFreshTokenAsync(connectionId, CancellationToken.None);
        }

        private async Task SignInAtAtlassian(int connectionId, int tokenLifetimeInSeconds = AnHour)
        {
            atlassian.TokenLifetimeInSeconds = tokenLifetimeInSeconds;
            using var scope = harness.NewScope();
            var signIn = scope.ServiceProvider.GetRequiredService<IOAuthService>();
            var page = await signIn.InitiateAsync(connectionId, CancellationToken.None);
            await signIn.CompleteAsync("code-from-atlassian", QueryHelpers.ParseQuery(page.Query)["state"].ToString(), CancellationToken.None);
        }

        private async Task<ConnectionSaveOutcome> Save(int connectionId, Action<WorkTrackingSystemConnection> edit)
        {
            using var scope = harness.NewScope();
            var save = await Open(scope, connectionId);
            edit(save.Connection);

            return await Commit(scope, save);
        }

        private async Task FetchTheWorkItems(int connectionId)
        {
            using var scope = harness.NewScope();
            var team = new Team { Id = 1, Name = "Payments Team", WorkTrackingSystemConnectionId = connectionId, DataRetrievalValue = "project = PAY" };
            var connection = scope.ServiceProvider.GetRequiredService<IConnectionReader>().Find(connectionId)!;
            await scope.ServiceProvider.GetRequiredService<IWorkTrackingConnectorFactory>()
                .GetWorkTrackingConnector(connection.WorkTrackingSystem)
                .GetWorkItemsForTeam(new TeamOnItsConnection(team, connection), CancellationToken.None);
        }

        private async Task TestTheConnection(int connectionId)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IConnectionHealthService>().TestConnectionAsync(connectionId);
        }

        private async Task<ConnectionHealthDto> TheHealthShown(int connectionId)
        {
            using var scope = harness.NewScope();
            return (await scope.ServiceProvider.GetRequiredService<IConnectionHealthService>().GetHealthAsync()).Single(row => row.ConnectionId == connectionId);
        }

        private WorkTrackingSystemConnectionDto TheConnectionAsListed(int connectionId)
        {
            using var scope = harness.NewScope();
            var answer = ActivatorUtilities.CreateInstance<WorkTrackingSystemConnectionsController>(scope.ServiceProvider).GetWorkTrackingSystemConnections();
            return ((IEnumerable<WorkTrackingSystemConnectionDto>)((OkObjectResult)answer.Result!).Value!).Single(row => row.Id == connectionId);
        }

        private async Task<OAuthCredential?> SignIn(int connectionId)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().OAuthCredentials
                .AsNoTracking()
                .SingleOrDefaultAsync(credential => credential.WorkTrackingSystemConnectionId == connectionId);
        }

        private async Task<string?> StoredOption(int connectionId, string key)
        {
            using var scope = harness.NewScope();
            var connection = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections
                .AsNoTracking()
                .Include(candidate => candidate.Options)
                .SingleAsync(candidate => candidate.Id == connectionId);
            var option = connection.Options.SingleOrDefault(candidate => candidate.Key == key);
            return option is { IsSecret: true } ? Crypto.Read(option.Value).PlainText : option?.Value;
        }

        private void RegisterTheConnectionPorts(IServiceCollection services)
        {
            var settings = new Mock<IAppSettingService>();
            settings.Setup(each => each.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });
            settings.Setup(each => each.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60 });
            var clients = new Mock<IHttpClientFactory>();
            clients.Setup(factory => factory.CreateClient(JiraOAuthProvider.HttpClientName)).Returns(() => new HttpClient(atlassian, disposeHandler: false));

            services.AddSingleton<ICryptoService>(Crypto);
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(TestToday.FrozenNow));
            services.AddSingleton(Mock.Of<IServiceConfig>(config => config.BaseUrl == "https://lighthouse.example" && config.OAuthStateSecret == "a-state-secret-only-this-scenario-knows"));
            services.AddSingleton(Mock.Of<IDomainEventDispatcher>());
            services.AddSingleton(Mock.Of<ITerminologyService>());
            services.AddSingleton(settings.Object);
            services.AddSingleton(clients.Object);
            services.AddSingleton<HttpMessageHandler>(jira);
            services.AddHttpContextAccessor();
            services.AddSingleton<Lighthouse.Backend.Cache.Cache<string, object>>();
            services.AddSingleton<IDescriptionBlockMerger, DeliveryForecastBlockRenderer>();
            services.AddScoped<IWorkTrackingConnectorFactory, WorkTrackingConnectorFactory>();
            services.AddScoped<ConnectionHealthVerdictRepository>();
            services.AddScoped<IWorkTrackingSystemConnectionUsage, WorkTrackingSystemConnectionUsage>();
            services.AddScoped<DefaultsNamingFields>();
            services.AddScoped<IConnectionSaveService, ConnectionSaveService>();
        }

        private sealed record AskedOfJira(string Url, string? Token);

        /// <summary>Every Jira site and the Atlassian gateway in front of them: an empty project that remembers each request and the token sent with it.</summary>
        private sealed class JiraThatRemembersWhatItWasAsked : HttpMessageHandler
        {
            private readonly ConcurrentQueue<AskedOfJira> requests = new();

            public IReadOnlyCollection<AskedOfJira> Requests => requests;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var url = request.RequestUri!.ToString();
                requests.Enqueue(new AskedOfJira(url, request.Headers.Authorization?.Parameter));

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(AnswerTo(url), Encoding.UTF8, "application/json") });
            }

            private static string AnswerTo(string url) => url switch
            {
                _ when url.EndsWith("/_edge/tenant_info", StringComparison.Ordinal) => """{"cloudId":"cloud-of-the-site"}""",
                _ when url.Contains("/search", StringComparison.Ordinal) => """{"issues":[],"isLast":true}""",
                _ when url.EndsWith(JiraRestRoutes.Myself, StringComparison.Ordinal) => "{}",
                _ when url.EndsWith("/field", StringComparison.Ordinal) => """[{"id":"customfield_10001","key":"customfield_10001","name":"Flagged"}]""",
                _ when url.EndsWith("/status", StringComparison.Ordinal) || url.EndsWith("/issuetype", StringComparison.Ordinal) => """[{"id":"1","name":"To Do","untranslatedName":"To Do"}]""",
                _ => "[]",
            };
        }

        /// <summary>Atlassian's token endpoint: a numbered token for each sign-in and renewal, a renewal only once it may be answered.</summary>
        private sealed class AtlassianThatHandsOutTokens : HttpMessageHandler
        {
            private readonly TaskCompletionSource renewalAsked = new(TaskCreationOptions.RunContinuationsAsynchronously);

            private readonly TaskCompletionSource renewalMayBeAnswered = new(TaskCreationOptions.RunContinuationsAsynchronously);

            private int tokensHandedOut;

            public int TokenLifetimeInSeconds { get; set; }

            // Bounded so that a renewal which never asks ends the test instead of holding up the run.
            public Task ARenewalWasAsked => renewalAsked.Task.WaitAsync(TimeSpan.FromSeconds(30));

            public static string TokenNumber(int number) => $"token-of-sign-in-{number}";

            public void AnswerTheRenewal() => renewalMayBeAnswered.SetResult();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var form = await request.Content!.ReadAsStringAsync(cancellationToken);
                if (form.Contains("grant_type=refresh_token", StringComparison.Ordinal))
                {
                    renewalAsked.SetResult();
                    await renewalMayBeAnswered.Task;
                }

                var number = Interlocked.Increment(ref tokensHandedOut);
                var answer = new { access_token = TokenNumber(number), refresh_token = $"renewal-{number}", expires_in = TokenLifetimeInSeconds, token_type = "Bearer", scope = "read:jira-work offline_access" };
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(answer), Encoding.UTF8, "application/json") };
            }
        }
    }
}
