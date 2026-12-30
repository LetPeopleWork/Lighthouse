using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Lighthouse.Backend.Tests.Platform.Host
{
    /// <summary>
    /// A request is ended after thirty seconds, unless one of its fields asks a tracker: how long that may take is set on the
    /// connection. The scenarios move the installation's clock, so none of them waits.
    /// </summary>
    [TestFixture]
    public class OnlyTrackerQuestionsMayTakeLongerTest : ConnectionsWithAStandInTracker
    {
        private const string EndedForItsTime = "HC0045";

        // Only a scenario that fails waits this long.
        private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

        private static readonly Dictionary<string, object?> AConnectionToCheck = new()
        {
            ["connection"] = new Dictionary<string, object?>
            {
                ["tracker"] = "JIRA",
                ["signInMethod"] = "jira.cloud",
                ["options"] = OptionsAt("https://payments.atlassian.net", "made-up-secret", "alex@example.test"),
            },
        };

        private FakeTimeProvider clock = null!;

        private SomethingSlow slow = null!;

        private TimeSpan limitOfTheLibrary;

        [SetUp]
        public Task GivenFieldsThatTakeLong()
        {
            clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
            slow = new SomethingSlow();
            return GivenConnectionsCanBeChanged(
                services =>
                {
                    services.AddSingleton<TimeProvider>(clock);
                    services.AddSingleton(slow);
                },
                schema => schema
                    .AddTypeExtension<ASlowQuestion>()
                    .AddTypeExtension<ASlowChange>()
                    .ModifyRequestOptions(options => limitOfTheLibrary = options.ExecutionTimeout));
        }

        [TestCase("query Slow { somethingSlow }", TestName = "A read that asks no tracker is ended after thirty seconds")]
        [TestCase("mutation Slow { changeSomethingSlowly }", TestName = "A change that asks no tracker is ended after thirty seconds")]
        [TestCase("query Slow { somethingSlow } mutation NotAsked($connection: ConnectionToCheck!) { checkConnection(connection: $connection) { code message technicalDetails field } }", TestName = "A read sent along with a check that is not the one asked is ended after thirty seconds")]
        public async Task A_request_that_asks_no_tracker_is_ended_after_thirty_seconds(string request)
        {
            var asked = WhenTheOperationIsAsked(Alex, request, "Slow");
            await Task.WhenAny(asked, slow.Started).WaitAsync(Patience);

            clock.Advance(TimeSpan.FromSeconds(29));
            var endedEarly = slow.WasEnded;
            clock.Advance(TimeSpan.FromSeconds(2));
            var answer = await AnswerOf(asked);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(endedEarly, Is.False, "WHAT: the request was ended before thirty seconds were over. WHY: the usual limit stays what it was. HOW: end it after thirty seconds.");
            Assert.That(RefusalIn(answer), Is.EqualTo(EndedForItsTime), "WHAT: the request was not ended for taking too long. WHY: only a request that asks a tracker may take longer, and the caller must see the same reason as before. HOW: end every other request after thirty seconds, measured with the clock of the installation, and answer the timeout.");
        }

        [TestCase("mutation Check($connection: ConnectionToCheck!) { checkConnection(connection: $connection) { code message technicalDetails field } }", TestName = "A check may take ten minutes")]
        [TestCase("mutation Check($connection: ConnectionToCheck!) { ...TheCheck } fragment TheCheck on Mutation { checkConnection(connection: $connection) { code message technicalDetails field } }", TestName = "A check asked through a fragment may take ten minutes")]
        [TestCase("mutation Check($connection: ConnectionToCheck!) { changeSomethingSlowly checkConnection(connection: $connection) { code message technicalDetails field } }", TestName = "A check together with a slow change that asks no tracker may take ten minutes")]
        public async Task A_request_that_asks_a_tracker_waits_for_its_answer(string request)
        {
            TheTracker.TakesItsTime();
            var asked = WhenAsked(Alex, request, AConnectionToCheck);
            await Task.WhenAny(asked, TheTracker.WasAsked, slow.Started).WaitAsync(Patience);

            clock.Advance(TimeSpan.FromMinutes(10));
            slow.LetGo();
            TheTracker.LetGo();
            var answer = await AnswerOf(asked);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(VerdictIn(answer), Is.EqualTo("valid | Connection validated successfully. |  | "), "WHAT: the tracker's answer did not arrive. WHY: how long a tracker may take is set on the connection, as over REST. HOW: set no limit for a request with at least one field that asks a tracker.");
            Assert.That(limitOfTheLibrary, Is.GreaterThan(TimeSpan.FromDays(1)), "WHAT: the GraphQL library still ends every request itself. WHY: its limit holds for the whole schema and would cut a slow tracker off. HOW: set it out of the way and let Lighthouse keep the limit.");
        }

        [Test]
        public async Task A_request_ends_when_the_caller_leaves_whether_or_not_it_asks_a_tracker()
        {
            TheTracker.TakesItsTime();

            var checkEnded = await WhenTheCallerLeaves(Alex, CheckConnection, AConnectionToCheck, TheTracker.WasAsked, Patience);
            var readEnded = await WhenTheCallerLeaves(Alex, "query Slow { somethingSlow }", new Dictionary<string, object?>(), slow.Started, Patience);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(TheTracker.Questions, Has.Count.EqualTo(1), "WHAT: the tracker was not asked. WHY: this scenario is about leaving while it is. HOW: ask it.");
            Assert.That((checkEnded, readEnded), Is.EqualTo((true, true)), "WHAT: a request goes on although nobody waits for it. WHY: without a limit it could stay open for as long as the tracker is silent. HOW: end it when the caller leaves.");
        }

        private async Task<string> AnswerOf(Task<string> asked)
        {
            var ended = await EndsWithin(asked, Patience);
            slow.LetGo();
            TheTracker.LetGo();
            var answer = await asked;
            return ended ? answer : """{"errors":[{"message":"the request was still running"}]}""";
        }
    }

    /// <summary>What the two slow fields wait for: it ends when a scenario lets it go or when the request is ended.</summary>
    internal sealed class SomethingSlow
    {
        private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource<string> end = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private CancellationToken request;

        public Task Started => started.Task;

        public bool WasEnded => request.IsCancellationRequested;

        public void LetGo() => end.TrySetResult("done");

        public Task<string> WaitFor(CancellationToken cancellationToken)
        {
            request = cancellationToken;
            started.TrySetResult();
            return end.Task.WaitAsync(cancellationToken);
        }
    }

    [ExtendObjectType("Query")]
    internal sealed class ASlowQuestion
    {
        [ChecksAccessItself("Holds nothing: it only takes long, for the scenarios about time.")]
        public Task<string> GetSomethingSlow([Service] SomethingSlow slow, CancellationToken cancellationToken) => slow.WaitFor(cancellationToken);
    }

    [ExtendObjectType("Mutation")]
    internal sealed class ASlowChange
    {
        [ChecksAccessItself("Changes nothing: it only takes long, for the scenarios about time.")]
        public Task<string> ChangeSomethingSlowly([Service] SomethingSlow slow, CancellationToken cancellationToken) => slow.WaitFor(cancellationToken);
    }
}
