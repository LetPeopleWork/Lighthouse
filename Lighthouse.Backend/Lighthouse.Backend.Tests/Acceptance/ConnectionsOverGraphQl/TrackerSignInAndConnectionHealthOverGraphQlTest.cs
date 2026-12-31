using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.ConnectionHealth;
using Lighthouse.Backend.Models.OAuth;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.OAuth;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.OAuth;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl
{
    /// <summary>
    /// Signing in at a tracker, signing out and the health of the connections, asked over GraphQL with no web host. The provider
    /// and the tracker are stand-ins.
    /// </summary>
    [TestFixture]
    public class TrackerSignInAndConnectionHealthOverGraphQlTest : ConnectionsWithAStandInTracker
    {
        private const int WithAToken = 1;
        private const int SignsIn = 2;

        private const string Method = "jira.oauth";
        private const string StoredClientSecret = "made-up-client-secret";
        private const string StoredToken = "made-up-grant";

        private const string StartSignIn =
            "mutation StartTrackerSignIn($id: Int!) { startTrackerSignIn(connectionId: $id) { authorizationUrl refusal { reason } } }";

        private const string EndSignIn = "mutation EndTrackerSignIn($id: Int!) { endTrackerSignIn(connectionId: $id) { refusal { reason } } }";

        private const string HealthAsked = "connectionId connectionName tracker state message observedAt";

        private const string HealthList = $"query ConnectionHealth {{ connectionHealth {{ {HealthAsked} }} }}";

        private const string TestIt = $"mutation TestConnection($id: Int!) {{ testConnection(id: $id) {{ {HealthAsked} }} }}";

        public enum Entry
        {
            StartingASignIn,
            EndingASignIn,
            ReadingTheHealth,
            TestingAConnection,
        }

        private readonly CommandsRun commands = new();

        private Mock<IOAuthProvider> provider = null!;

        private FakeTimeProvider time = null!;

        private bool premium;

        [SetUp]
        public async Task GivenAProviderAndATrackerThatAreStandIns()
        {
            premium = true;
            time = new FakeTimeProvider(TestToday.FrozenNow);
            provider = new Mock<IOAuthProvider>();
            provider.SetupGet(one => one.ProviderKey).Returns(Method);
            provider.Setup(one => one.ScopesFor(It.IsAny<WorkItemRights>())).Returns([]);
            provider.Setup(one => one.BuildAuthorizationUrl(It.IsAny<OAuthFlowContext>()))
                .Returns((OAuthFlowContext flow) => new Uri($"https://provider.example/authorize?client={flow.ClientId}&state={flow.State}&redirect={flow.RedirectUri}"));

            var state = new Mock<IOAuthStateTokenIssuer>();
            state.Setup(one => one.Issue(It.IsAny<int>(), It.IsAny<string>())).Returns((int connection, string _) => $"state-of-{connection}");
            var licence = new Mock<ILicenseService>();
            licence.Setup(one => one.CanUsePremiumFeatures()).Returns(() => premium);

            await GivenConnectionsCanBeChanged(services =>
            {
                services.AddScoped<ConnectionHealthVerdictRepository>();
                services.AddHttpContextAccessor();
                services.AddSingleton(Mock.Of<IServiceConfig>(config => config.BaseUrl == "https://lighthouse.example"));
                services.AddSingleton<TimeProvider>(time);
                services.AddSingleton(licence.Object);
                services.RemoveAll<IOAuthProvider>();
                services.AddSingleton(provider.Object);
                services.AddSingleton(state.Object);
                services.ConfigureDbContext<LighthouseAppContext>(options => options.AddInterceptors(commands));
            });
        }

        // --- Signing in and out ---

        [Test]
        public async Task Starting_a_sign_in_answers_the_address_at_the_provider_that_REST_answers()
        {
            await GivenAConnectionWithATokenAndOneThatSignsIn();

            var answer = await WhenAsked(Alex, StartSignIn, Id(SignsIn));
            var overRest = await TheAddressRestAnswers(SignsIn);

            var expected = "https://provider.example/authorize?client=lighthouse-app&state=state-of-2&redirect=https://lighthouse.example/api/oauth/callback";
            using (Assert.EnterMultipleScope())
            {
                Assert.That(overRest, Is.EqualTo(expected), "WHAT: REST answered another address. WHY: both ways start the same sign-in. HOW: keep the REST answer.");
                Assert.That(Payload(answer, "startTrackerSignIn"), Is.EqualTo($$"""{"authorizationUrl":"{{expected}}","refusal":null}"""),
                    $"WHAT: the answer was {answer}. WHY: the app opens this address in the popup. HOW: answer the address the sign-in port gives.");
            }
        }

        [Test]
        public async Task Ending_a_sign_in_forgets_the_stored_grant()
        {
            await GivenAConnectionWithATokenAndOneThatSignsIn();

            var answer = await WhenAsked(Alex, EndSignIn, Id(SignsIn));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Payload(answer, "endTrackerSignIn"), Is.EqualTo("""{"refusal":null}"""), $"WHAT: the answer was {answer}. WHY: the app says the connection is signed out. HOW: answer without a refusal.");
                Assert.That(TheStoredSignIn(), Is.EqualTo($"Disconnected [{Sealed("")}] [{Sealed("")}]"), "WHAT: the grant is still usable. WHY: signing out has to end it. HOW: hand the connection to the stored-grant port.");
            }
        }

        [TestCase(StartSignIn, "startTrackerSignIn", """{"authorizationUrl":null,"refusal":{"reason":"NOT_PREMIUM"}}""", TestName = "Without Premium no sign-in is started")]
        [TestCase(EndSignIn, "endTrackerSignIn", """{"refusal":{"reason":"NOT_PREMIUM"}}""", TestName = "Without Premium a sign-in is not ended")]
        public async Task Signing_in_and_out_needs_Premium(string request, string change, string refused)
        {
            await GivenAConnectionWithATokenAndOneThatSignsIn();
            premium = false;

            var answer = await WhenAsked(Alex, request, Id(SignsIn));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Payload(answer, change), Is.EqualTo(refused), $"WHAT: the answer was {answer}. WHY: REST asks for Premium here. HOW: ask the licence and answer the reason.");
                Assert.That(provider.Invocations.Count(call => call.Method.Name == nameof(IOAuthProvider.BuildAuthorizationUrl)), Is.Zero, "WHAT: a sign-in was started. WHY: it needs Premium. HOW: ask the licence first.");
                Assert.That(TheStoredSignIn(), Is.EqualTo($"Valid [{Sealed($"{StoredToken}-access")}] [{Sealed($"{StoredToken}-refresh")}]"), "WHAT: the grant changed. WHY: ending it needs Premium, as over REST. HOW: ask the licence first.");
            }
        }

        [Test]
        public async Task A_connection_that_signs_in_with_no_provider_gets_no_address_and_has_nothing_to_end()
        {
            await GivenAConnectionWithATokenAndOneThatSignsIn();

            var started = await WhenAsked(Alex, StartSignIn, Id(WithAToken));
            var ended = await WhenAsked(Alex, EndSignIn, Id(WithAToken));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(FailedWhileRunning(started, "startTrackerSignIn"), Is.True, $"WHAT: the answer was {started}. WHY: REST fails too, and there is no address to open. HOW: let the request fail and answer no address.");
                Assert.That(Payload(ended, "endTrackerSignIn"), Is.EqualTo("""{"refusal":null}"""), $"WHAT: the answer was {ended}. WHY: over REST ending what never began succeeds. HOW: answer without a refusal.");
            }
        }

        // --- Health ---

        [Test]
        public async Task The_health_of_every_connection_is_what_REST_answers_and_nothing_unobserved_is_healthy()
        {
            var observed = new DateTime(2026, 7, 30, 8, 15, 0, DateTimeKind.Utc);
            await GivenConnections(
                Jira(1, "Alpha", "jira.cloud"), Jira(2, "Bravo", "jira.cloud"), Jira(3, "Charlie", "jira.cloud"),
                Jira(4, "Delta", Method), Jira(5, "Echo", Method), Jira(6, "Foxtrot", Method));
            await Seed(context => context.AddRange(
                AVerdict(2, ConnectionHealthState.Healthy, "Connected.", observed),
                AVerdict(3, ConnectionHealthState.Unreachable, "The tracker did not answer.", observed),
                ASignIn(4, OAuthCredentialStatus.Valid, observed),
                ASignIn(5, OAuthCredentialStatus.Disconnected, observed)));
            premium = false;

            var answer = await WhenAsked(Alex, HealthList);
            var overRest = await TheHealthRestAnswers();

            string[] expected =
            [
                "1 Alpha (jira) unknown | no sentence | no time",
                "2 Bravo (jira) healthy | Connected. | 2026-07-30 08:15",
                "3 Charlie (jira) unreachable | The tracker did not answer. | 2026-07-30 08:15",
                "4 Delta (jira) unknown | no sentence | no time",
                "5 Echo (jira) authenticationfailed | The authorisation for 'Echo' is no longer valid. Reconnect it to restore access. | 2026-07-30 08:15",
                "6 Foxtrot (jira) authenticationfailed | The authorisation for 'Foxtrot' is no longer valid. Reconnect it to restore access. | no time",
            ];
            using (Assert.EnterMultipleScope())
            {
                Assert.That(overRest, Is.EqualTo(expected), "WHAT: REST answered other figures. WHY: its answer stays. HOW: keep the health rules.");
                Assert.That(HealthIn(answer, "connectionHealth"), Is.EqualTo(expected), "WHAT: GraphQL answered other figures. WHY: the popover shows them. HOW: answer what the health query gives.");
            }
        }

        [Test]
        public async Task Testing_a_connection_answers_the_new_verdict_and_the_list_tells_it_afterwards()
        {
            await GivenConnections(Jira(1, "Alpha", "jira.cloud"), Jira(2, "Bravo", "jira.cloud"));
            TheTracker.Answers = _ => Task.FromResult(ConnectionValidationResult.Failure("authentication_failed", "Jira refused the token."));

            var answer = await WhenAsked(Alex, TestIt, Id(1));
            var listed = await WhenAsked(Alex, HealthList);

            var tested = $"1 Alpha (jira) authenticationfailed | Jira refused the token. | {TestToday.FrozenNow.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}";
            using (Assert.EnterMultipleScope())
            {
                Assert.That(HealthIn(answer, "testConnection"), Is.EqualTo(new[] { tested }), "WHAT: the test answered something else. WHY: the popover writes this into the row. HOW: answer what the health check gives.");
                Assert.That(HealthIn(listed, "connectionHealth"), Is.EqualTo(new[] { tested, "2 Bravo (jira) unknown | no sentence | no time" }), "WHAT: the list tells something else. WHY: a verdict is stored, and only for the tested connection. HOW: test through the health check.");
                Assert.That(TheTracker.Questions, Has.Count.EqualTo(1), "WHAT: the tracker was not asked exactly once. WHY: a test is one question. HOW: call the health check once.");
            }
        }

        [Test]
        public async Task A_test_of_a_connection_waits_for_its_tracker_longer_than_thirty_seconds()
        {
            await GivenConnections(Jira(1, "Alpha", "jira.cloud"));
            TheTracker.TakesItsTime();

            var request = WhenAsked(Alex, TestIt, Id(1));
            await Task.WhenAny(request, TheTracker.WasAsked).WaitAsync(TimeSpan.FromSeconds(5));
            time.Advance(TimeSpan.FromMinutes(10));
            TheTracker.LetGo();
            var answer = await request.WaitAsync(TimeSpan.FromSeconds(5));

            Assert.That(JsonNode.Parse(answer)?["data"]?["testConnection"]?["state"]?.GetValue<string>(), Is.EqualTo("HEALTHY"),
                $"WHAT: the answer was {answer}. WHY: how long a tracker may take is set on its connection. HOW: mark the field as one that asks the tracker.");
        }

        [Test]
        public async Task The_health_list_runs_as_many_database_commands_for_thirty_connections_as_for_three()
        {
            await GivenConnections([.. Enumerable.Range(1, 3).Select(number => Jira(number, $"Tracker {number}", Method))]);
            var forThree = await TheCommandsOfTheHealthList(expectedRows: 3);
            await GivenConnections([.. Enumerable.Range(4, 27).Select(number => Jira(number, $"Tracker {number}", Method))]);

            var forThirty = await TheCommandsOfTheHealthList(expectedRows: 30);

            Assert.That(forThirty, Is.EqualTo(forThree), "WHAT: more connections ran more commands. WHY: REST reads them all at once. HOW: answer from the health query, never one connection at a time.");
        }

        // --- Who may ask, and what is never told ---

        [TestCase(Entry.StartingASignIn)]
        [TestCase(Entry.EndingASignIn)]
        [TestCase(Entry.ReadingTheHealth)]
        [TestCase(Entry.TestingAConnection)]
        public async Task Only_a_System_Admin_gets_in_whether_or_not_the_connection_exists(Entry entry)
        {
            await GivenAConnectionWithATokenAndOneThatSignsIn();
            var unit = await GivenAUnitOn(SignsIn, level: 1, number: 1);
            var request = RequestOf(entry);
            premium = false;

            await GivenInesMayRead(unit);
            var asAReader = new[] { await WhenAsked(Ines, request, Id(SignsIn)), await WhenAsked(Ines, request, Id(NotStored)) };
            await GivenInesMayChange(unit);
            var asAUnitAdmin = new[] { await WhenAsked(Ines, request, Id(SignsIn)), await WhenAsked(Ines, request, Id(NotStored)) };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asAReader.Concat(asAUnitAdmin).Select(RefusalIn), Is.All.EqualTo("not-allowed"),
                    "WHAT: not refused alike. WHY: the right comes first, before Premium and before looking for the connection. HOW: ask for System Admin.");
                Assert.That(provider.Invocations.Count(call => call.Method.Name == nameof(IOAuthProvider.BuildAuthorizationUrl)), Is.Zero, "WHAT: a sign-in was started. WHY: the caller may not. HOW: check the right before the port.");
                Assert.That(TheStoredSignIn(), Does.StartWith("Valid"), "WHAT: the grant changed. WHY: the caller may not. HOW: check the right before the port.");
                Assert.That(TheTracker.Questions, Is.Empty, "WHAT: the tracker was asked. WHY: the caller may not. HOW: check the right before the port.");
            }
        }

        [TestCase(Entry.StartingASignIn)]
        [TestCase(Entry.EndingASignIn)]
        [TestCase(Entry.TestingAConnection)]
        public async Task A_connection_that_does_not_exist_is_not_found(Entry entry)
        {
            await GivenAConnectionWithATokenAndOneThatSignsIn();

            var answer = await WhenAsked(Alex, RequestOf(entry), Id(NotStored));

            Assert.That(RefusalIn(answer), Is.EqualTo("not-found"), "WHAT: a missing connection was not named as missing. WHY: the app tells this apart from a failure. HOW: answer not-found.");
        }

        [TestCase(Entry.StartingASignIn, "state=state-of-2")]
        [TestCase(Entry.EndingASignIn, "\"refusal\":null")]
        [TestCase(Entry.ReadingTheHealth, "Jira refused the token.")]
        [TestCase(Entry.TestingAConnection, "Jira refused the token.")]
        public async Task No_stored_secret_is_in_an_answer_or_in_the_log(Entry entry, string whatTheAnswerHolds)
        {
            await GivenAConnectionWithATokenAndOneThatSignsIn();
            await Seed(context => context.Add(AVerdict(SignsIn, ConnectionHealthState.AuthenticationFailed, "Jira refused the token.", TestToday.FrozenNow.UtcDateTime)));
            TheTracker.Answers = _ => Task.FromResult(ConnectionValidationResult.Failure("authentication_failed", "Jira refused the token."));

            var answer = await WhenAsked(Alex, RequestOf(entry), Id(SignsIn));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Does.Contain(whatTheAnswerHolds).And.Not.Contain("\"errors\""), "WHAT: the entry did not answer. WHY: an error holds no secret by chance. HOW: answer the entry.");
                foreach (var secret in new[] { StoredClientSecret, Sealed(StoredClientSecret), StoredToken, Sealed($"{StoredToken}-access"), Sealed($"{StoredToken}-refresh") })
                {
                    Assert.That(answer, Does.Not.Contain(secret), "WHAT: a stored secret is in the answer. WHY: it never leaves the server. HOW: answer no field that holds it.");
                    Assert.That(EverythingLogged, Has.None.Contains(secret), "WHAT: a stored secret is in the log. WHY: logs are sent to others. HOW: log no secret.");
                }
            }
        }

        // --- Given ---

        private async Task GivenAConnectionWithATokenAndOneThatSignsIn()
        {
            await GivenConnections(Jira(WithAToken, "Billing", "jira.cloud"), Jira(SignsIn, "Payments", Method));
            await Seed(context => context.Add(ASignIn(SignsIn, OAuthCredentialStatus.Valid, TestToday.FrozenNow.UtcDateTime)));
        }

        private static WorkTrackingSystemConnection Jira(int id, string name, string method)
            => AConnection(id, name, WorkTrackingSystems.Jira, method,
                Plain(OAuthWorkTrackingOptionNames.ClientId, Sealed("lighthouse-app")),
                Secret(OAuthWorkTrackingOptionNames.ClientSecret, Sealed(StoredClientSecret)));

        private static OAuthCredential ASignIn(int connection, OAuthCredentialStatus status, DateTime updated)
            => new()
            {
                WorkTrackingSystemConnectionId = connection,
                AccessToken = $"{StoredToken}-access",
                RefreshToken = $"{StoredToken}-refresh",
                Status = status,
                UpdatedAt = new DateTimeOffset(updated, TimeSpan.Zero),
            };

        private static ConnectionHealthVerdict AVerdict(int connection, ConnectionHealthState state, string message, DateTime observed)
            => new() { WorkTrackingSystemConnectionId = connection, State = state, Message = message, ObservedAt = observed };

        // --- When ---

        private static string RequestOf(Entry entry) => entry switch
        {
            Entry.StartingASignIn => StartSignIn,
            Entry.EndingASignIn => EndSignIn,
            Entry.ReadingTheHealth => HealthList,
            _ => TestIt,
        };

        private static Dictionary<string, object?> Id(int id) => new() { ["id"] = id };

        private async Task<int> TheCommandsOfTheHealthList(int expectedRows)
        {
            commands.Count = 0;
            var answer = await WhenAsked(Alex, HealthList);
            var counted = commands.Count;
            Assert.That(HealthIn(answer, "connectionHealth"), Has.Length.EqualTo(expectedRows), $"the list was {answer}");
            return counted;
        }

        private async Task<string> TheAddressRestAnswers(int connection)
        {
            using var scope = TheHarness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<OAuthController>(scope.ServiceProvider);
            var answer = (OkObjectResult)await controller.Connect(Method, new OAuthConnectRequest(connection), CancellationToken.None);
            return JsonSerializer.SerializeToNode(answer.Value)!["authorizationUrl"]!.GetValue<string>();
        }

        private async Task<string[]> TheHealthRestAnswers()
        {
            using var scope = TheHarness.NewScope();
            var controller = ActivatorUtilities.CreateInstance<ConnectionHealthController>(scope.ServiceProvider);
            var answer = (OkObjectResult)(await controller.GetHealth()).Result!;
            return [.. ((IEnumerable<ConnectionHealthDto>)answer.Value!).Select(one => Line(one.ConnectionId, one.ConnectionName, one.WorkTrackingSystem, one.State, one.Message, one.ObservedAt))];
        }

        // --- Reading the answer ---

        /// <summary>What one change answered, or the whole answer when it holds none.</summary>
        private static string Payload(string answer, string change)
            => JsonNode.Parse(answer)?["data"]?[change] is JsonObject payload
                ? payload.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })
                : answer;

        /// <summary>True when the field was run and failed; a request the schema does not know is not run at all.</summary>
        private static bool FailedWhileRunning(string answer, string field)
            => JsonNode.Parse(answer)?["errors"] is JsonArray errors
                && errors.Any(error => error?["path"]?[0]?.GetValue<string>() == field)
                && !answer.Contains("https://", StringComparison.Ordinal);

        private static string[] HealthIn(string answer, string field)
        {
            var data = JsonNode.Parse(answer)?["data"]?[field];
            IEnumerable<JsonNode?> rows = data switch
            {
                JsonArray listed => listed,
                JsonObject one => [one],
                _ => [],
            };

            return data is null
                ? [answer]
                : [.. rows.Select(row => Line(
                    row!["connectionId"]!.GetValue<int>(),
                    row["connectionName"]!.GetValue<string>(),
                    row["tracker"]!.GetValue<string>(),
                    row["state"]!.GetValue<string>(),
                    row["message"]?.GetValue<string>(),
                    row["observedAt"] is { } at ? DateTimeOffset.Parse(at.GetValue<string>(), CultureInfo.InvariantCulture).UtcDateTime : null))];
        }

        // REST and GraphQL spell the members of an enum differently.
        private static string Line(int id, string name, string tracker, string state, string? message, DateTime? observed)
            => $"{id} {name} ({OneWordOf(tracker)}) {OneWordOf(state)} | {message ?? "no sentence"} | {observed?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "no time"}";

        private static string OneWordOf(string member) => member.Replace("_", "", StringComparison.Ordinal).ToLowerInvariant();

        private string TheStoredSignIn()
        {
            using var scope = TheHarness.NewScope();
            var stored = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().OAuthCredentials.AsNoTracking().Single(one => one.WorkTrackingSystemConnectionId == SignsIn);
            return $"{stored.Status} [{stored.AccessToken}] [{stored.RefreshToken}]";
        }

        private sealed class CommandsRun : DbCommandInterceptor
        {
            private int count;

            public int Count
            {
                get => Volatile.Read(ref count);
                set => Volatile.Write(ref count, value);
            }

            public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
            {
                Interlocked.Increment(ref count);
                return ValueTask.FromResult(result);
            }

            public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                Interlocked.Increment(ref count);
                return result;
            }
        }
    }
}
