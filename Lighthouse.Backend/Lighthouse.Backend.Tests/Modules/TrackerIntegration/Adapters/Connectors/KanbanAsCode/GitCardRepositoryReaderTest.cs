using System.Net.Http.Headers;
using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using Lighthouse.Backend.Tests.Acceptance.KanbanAsCode;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Serilog;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Reads real repositories served by git on this machine, and servers that behave badly. The HTTP client is set up as in the
    /// product; the only difference is that it trusts the certificate the test made.
    /// </summary>
    [TestFixture]
    public class GitCardRepositoryReaderTest
    {
        private const string Token = "a-secret-of-alex";

        private const string NotFoundOrNoAccess = "The repository was not found, or the token has no access to it.";

        private const string TheWayOut = "If the cards share the repository with other files, keep them on a branch of their own and name that branch in the connection.";

        // Only ends a test that would otherwise hang. No scenario takes this long.
        private static readonly TimeSpan LongEnough = TimeSpan.FromSeconds(30);

        private GitHost repositories = null!;

        private CapturedLogMessages log = null!;

        private ClockThatTellsWhenATimerEnds clock = null!;

        private ServiceProvider? services;

        [SetUp]
        public void StartTheGitHost()
        {
            repositories = GitHost.Start();
            log = new CapturedLogMessages();
            clock = new ClockThatTellsWhenATimerEnds();
        }

        [TearDown]
        public async Task StopEverything()
        {
            if (services is not null)
            {
                await services.DisposeAsync();
                services = null;
            }

            repositories.Dispose();
        }

        [TestCase("sha1")]
        [TestCase("sha256")]
        public async Task TheFilesOfTheNewestCommit_AreReadInBothFormatsOfGit(string format)
        {
            var repository = repositories.Add("backlog", format: format)
                .Commit("cards/LH1-1.md", "---\ntitle: Old\n---\n")
                .Commit("cards/LH1-1.md", "---\ntitle: New\n---\n")
                .Commit("src/deep/down/code.cs", "// not a card")
                .Commit("notes/much.md", new string('x', RepositoryFile.LargestInBytes + 1));

            var files = await Read(repository.Address);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(files.MarkdownFiles.Select(file => file.Path), Is.EquivalentTo((string[])["cards/LH1-1.md", "notes/much.md"]));
            Assert.That(files.MarkdownFiles.Select(file => file.Header).OfType<CardHeader.Readable>().Select(header => header.Fields.TextOf("title")), Is.EqualTo((string[])["New"]));
            Assert.That(files.MarkdownFiles.Select(file => file.Header).OfType<CardHeader.Unreadable>().Select(header => header.Reason), Is.EqualTo((string[])["larger than 1 MB"]));
        }

        [TestCase("", "trunk.md")]
        [TestCase("kanban", "kanban.md", "trunk.md")]
        [TestCase(" team/cards ", "kanban.md", "team.md", "trunk.md")]
        public async Task OnlyTheNamedBranchIsRead_OrTheDefaultOneWithoutAName(string branch, params string[] files)
        {
            var repository = repositories.Add("backlog", defaultBranch: "trunk").Commit("trunk.md", "On trunk.");
            repository.SwitchTo("kanban");
            repository.Commit("kanban.md", "On kanban.");
            repository.SwitchTo("team/cards");
            repository.Commit("team.md", "On team/cards.");
            repository.SwitchTo("trunk");

            Assert.That(PathsOf(await Read(repository.Address, branch)), Is.EquivalentTo((string[])[.. files]));
        }

        [TestCase("missing")]
        [TestCase("*")]
        [TestCase("main:refs/heads/other")]
        [TestCase("two words")]
        public void ABranchThatIsNotThere_IsNamed(string branch)
        {
            var repository = repositories.Add("backlog").Commit("README.md", "On main.");

            AssertRefused(() => Read(repository.Address, branch), $"There is no branch '{branch}' in this repository.");
        }

        [Test]
        public void ARepositoryWithoutACommit_IsRefused()
        {
            AssertRefused(() => Read(repositories.Add("backlog").Address), "The default branch of this repository has no commit yet.");
        }

        [Test]
        public async Task ReadsSideBySide_EachGetTheirOwnRepository()
        {
            var addresses = Enumerable.Range(1, 6).Select(number => repositories.Add($"backlog-{number}").Commit($"card-{number}.md", "Text.").Address).ToList();

            var read = await Task.WhenAll(addresses.Select(address => Read(address)));

            Assert.That(read.Select(files => files.MarkdownFiles.Single().Path), Is.EqualTo(Enumerable.Range(1, 6).Select(number => $"card-{number}.md")));
        }

        [Test]
        public async Task TheToken_GoesWithEveryRequestToTheAddressAndIsLoggedNowhere()
        {
            using var host = StandInHost.OverHttps(ServeTheRepositories);
            repositories.Add("backlog").Commit("LH1-1.md", "Text.");

            var files = await Read($"{host.Address}/backlog", token: Token, trusted: [host]);

            var expected = $"Basic {Convert.ToBase64String(Encoding.UTF8.GetBytes($"x-access-token:{Token}"))}";
            using var _ = Assert.EnterMultipleScope();
            Assert.That(PathsOf(files), Is.EqualTo((string[])["LH1-1.md"]));
            Assert.That(host.Requests.Select(request => request.Headers.GetValueOrDefault("Authorization")), Is.EqualTo((string[])[expected, expected, expected]));
            ThenNoSecretIsLogged();
        }

        [Test]
        public async Task AReadThatIsKept_IsGivenOnlyToAConnectionTheServerAdmitsInThisVeryRead()
        {
            using var host = StandInHost.OverHttps(request => TokenIn(request) == Token ? ServeTheRepositories(request) : Task.FromResult(StandInHost.Answer.Of(403)));
            repositories.Add("backlog").Commit("LH1-1.md", "Text.");
            var files = await Read($"{host.Address}/backlog", token: Token, trusted: [host]);

            using var _ = Assert.EnterMultipleScope();
            AssertRefused(() => Read($"{host.Address}/backlog", token: "another-token"), NotFoundOrNoAccess);
            Assert.That(await Read($"{host.Address}/backlog", token: Token), Is.SameAs(files));
            Assert.That(host.Requests.Count(request => request.Method == "GET"), Is.EqualTo(3), "Each read has to ask the server itself.");
        }

        private static readonly TestCaseData[] AnswersThatEndARead =
        [
            new TestCaseData(401, NotFoundOrNoAccess),
            new TestCaseData(200, "This address is not a git repository."),
        ];

        [TestCaseSource(nameof(AnswersThatEndARead))]
        public void AServerThatRefuses_IsAskedOnceAndItsWordsAreNotRepeated(int status, string message)
        {
            using var host = StandInHost.OverHttps(_ => StandInHost.Answer.Of(status, $"You sent {Token}"));

            using var _ = Assert.EnterMultipleScope();
            AssertRefused(() => Read($"{host.Address}/backlog", token: Token, trusted: [host]), message);
            Assert.That(host.Requests, Has.Count.EqualTo(1));
            ThenNoSecretIsLogged();
        }

        [Test]
        public void ARedirect_IsNotFollowedAndItsSecretsAreNotRepeated()
        {
            using var host = StandInHost.OverHttps(_ => StandInHost.Answer.RedirectTo($"https://alex:{Token}@git.example.test:8443/cards/info/refs?private_token={Token}#{Token}"));

            using var _ = Assert.EnterMultipleScope();
            AssertRefused(() => Read($"{host.Address}/backlog", token: Token, trusted: [host]), "The repository has another address now. Enter https://git.example.test:8443/cards instead.");
            Assert.That(host.Requests, Has.Count.EqualTo(1));
            ThenNoSecretIsLogged();
        }

        [TestCase("GET")]
        [TestCase("POST")]
        public void ARedirectToAnotherServer_SendsNothingThere(string redirected)
        {
            using var other = StandInHost.OverHttps(_ => StandInHost.Answer.Of(404));
            using var host = StandInHost.OverHttps(request => request.Method == redirected ? Task.FromResult(StandInHost.Answer.RedirectTo($"{other.Address}{request.Target}")) : ServeTheRepositories(request));
            repositories.Add("backlog").Commit("LH1-1.md", "Text.");

            using var _ = Assert.EnterMultipleScope();
            Assert.That(() => Read($"{host.Address}/backlog", token: Token, trusted: [host, other]), Throws.TypeOf<KanbanAsCodeReadException>());
            Assert.That(host.Requests.Last().Method, Is.EqualTo(redirected));
            Assert.That(other.Requests, Is.Empty);
        }

        [Test]
        public void ACertificateNobodyTrusts_EndsTheReadBeforeTheTokenIsSent()
        {
            using var host = StandInHost.OverHttps(ServeTheRepositories);

            using var _ = Assert.EnterMultipleScope();
            AssertRefused(() => Read($"{host.Address}/backlog", token: Token), "No secure connection to 127.0.0.1 is possible, because Lighthouse does not trust its certificate.");
            Assert.That(host.Requests, Is.Empty);
        }

        [Test]
        public void AServerThatIsNotThere_IsNamed()
        {
            AssertRefused(() => Read("http://127.0.0.1:1/backlog"), "The server 127.0.0.1 could not be reached, or the connection to it broke off. Check the address and try again.");
        }

        [Test]
        public async Task AServerThatStaysSilent_IsLeftAtTheTimeLimit()
        {
            using var host = StandInHost.Silent();
            var reading = Read($"{host.Address}/backlog");

            await host.UntilAsked(times: 1);
            clock.Advance(TimeSpan.FromSeconds(60));

            AssertRefused(() => reading, $"Reading the repository was not finished after 60 seconds, so Lighthouse stopped. {TheWayOut}");
        }

        [Test]
        public async Task AServerThatStopsInTheMiddleOfTheDownload_IsLeftAfterTheSameTimeAgain()
        {
            using var host = StandInHost.OverHttps(async request => await ServeTheRepositories(request) with { StopsAfter = request.Method == "POST" ? 40 : null });
            repositories.Add("backlog").Commit("LH1-1.md", "Text.");

            var reading = Read($"{host.Address}/backlog", trusted: [host]);

            await host.UntilAsked(times: 2);
            clock.Advance(TimeSpan.FromSeconds(60));

            AssertRefused(() => reading, $"Reading the repository was not finished after 60 seconds, so Lighthouse stopped. {TheWayOut}");
        }

        private static IEnumerable<TestCaseData> FilesThatNeedMuchMemory()
        {
            yield return new TestCaseData(new string('x', 400_000)).SetArgDisplayNames("a long text");
            yield return new TestCaseData($"---\nlabels: [{string.Join(',', Enumerable.Repeat('x', 5_000))}]\n---\n").SetArgDisplayNames("a short text whose header has many values");
        }

        [TestCaseSource(nameof(FilesThatNeedMuchMemory))]
        public void AFileThatNeedsMoreThanTheLimit_EndsTheRead(string text)
        {
            services = ServicesTrusting([], CardRepositoryReadSettings.Default with { MostBytes = 300_000 });
            var repository = repositories.Add("backlog").Commit("LH1-1.md", text);

            AssertRefused(() => Read(repository.Address), $"Reading the repository needs more than 0.3 MB, so Lighthouse stopped. {TheWayOut}");
        }

        [Test]
        public async Task TheTimeUntilAPlaceIsFree_IsNotPartOfTheTimeLimit()
        {
            var repository = repositories.Add("backlog").Commit("LH1-1.md", "Text.");
            var placesAreFree = new TaskCompletionSource<CardRepositoryFiles>(TaskCreationOptions.RunContinuationsAsynchronously);
            services = ServicesTrusting([]);
            foreach (var address in (string[])["https://git.example.test/one", "https://git.example.test/two"])
            {
                var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _ = services.GetRequiredService<RecentReads>().ReadAsync(
                    await ScriptedServer.Names(new string('1', 40), "side-band-64k", address),
                    _ =>
                    {
                        started.SetResult();
                        return placesAreFree.Task;
                    },
                    CancellationToken.None);
                await started.Task.WaitAsync(LongEnough);
            }

            var reading = Read(repository.Address);
            await clock.ATimerEnded.WaitAsync(LongEnough);
            clock.Advance(TimeSpan.FromSeconds(60));
            placesAreFree.SetResult(new CardRepositoryFiles([]));

            Assert.That(PathsOf(await reading.WaitAsync(LongEnough)), Is.EqualTo((string[])["LH1-1.md"]));
        }

        [Test]
        public void AConnectionThatBreaksInTheMiddleOfAnAnswer_IsNamedAsThat()
        {
            using var host = StandInHost.OverHttps(async request => await ServeTheRepositories(request) with { BreaksOffAfter = request.Method == "POST" ? 40 : null });
            repositories.Add("backlog").Commit("LH1-1.md", "Text.");

            AssertRefused(() => Read($"{host.Address}/backlog", trusted: [host]), "The server 127.0.0.1 could not be reached, or the connection to it broke off. Check the address and try again.");
        }

        [Test]
        public async Task ACancelledRead_EndsAtOnceAndIsNoRefusal()
        {
            using var host = StandInHost.Silent();
            using var cancelled = new CancellationTokenSource();
            var reading = Read($"{host.Address}/backlog", cancellationToken: cancelled.Token);

            await host.UntilAsked(times: 1);
            await cancelled.CancelAsync();

            Assert.That(() => reading.WaitAsync(LongEnough), Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public void AnAnswerThatIsNotGit_IsRefusedInPlainWords()
        {
            using var host = StandInHost.OverHttps(_ => new StandInHost.Answer(200, "application/x-git-upload-pack-advertisement", Encoding.UTF8.GetBytes($"Not git at all: {Token}")));

            AssertRefused(() => Read($"{host.Address}/backlog", trusted: [host]), "The repository could not be read, because the server did not answer the way git expects.");
        }

        private static string TokenIn(StandInHost.Request request)
            => Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers["Authorization"]["Basic ".Length..])).Split(':')[1];

        private static IEnumerable<string> PathsOf(CardRepositoryFiles files) => files.MarkdownFiles.Select(file => file.Path);

        private static void AssertRefused(Func<Task> read, string message)
            => Assert.That(read, Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(message));

        private void ThenNoSecretIsLogged()
        {
            log.AssertNothingLoggedMatching(Token);
            log.AssertNothingLoggedMatching(Convert.ToBase64String(Encoding.UTF8.GetBytes($"x-access-token:{Token}")));
        }

        private Task<CardRepositoryFiles> Read(string address, string branch = "", string? token = null, StandInHost[]? trusted = null, CancellationToken cancellationToken = default)
        {
            services ??= ServicesTrusting(trusted ?? []);
            return services.GetRequiredService<ICardRepositoryReader>().ReadAsync(CardRepositoryAddress.From(address, token), branch, cancellationToken);
        }

        private ServiceProvider ServicesTrusting(StandInHost[] hosts, CardRepositoryReadSettings? settings = null)
        {
            var collection = new ServiceCollection();
            collection.AddLogging(logging => logging
                .SetMinimumLevel(LogLevel.Trace)
                .AddSerilog(new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(log).CreateLogger(), dispose: true));
            collection.AddCardRepositoryReader();
            collection.AddSingleton(settings ?? CardRepositoryReadSettings.Default);
            collection.AddSingleton<TimeProvider>(clock);
            if (hosts.Length > 0)
            {
                collection.Configure<HttpClientFactoryOptions>(GitCardRepositoryReader.HttpClientName, options => options.HttpMessageHandlerBuilderActions.Add(
                    handler => ((SocketsHttpHandler)handler.PrimaryHandler).SslOptions.RemoteCertificateValidationCallback = (_, shown, _, _) => Array.Exists(hosts, host => host.Made(shown))));
            }

            var provider = collection.BuildServiceProvider();
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<GitCardRepositoryReaderTest>>().LogTrace("The test hears every line, this one too.");
            return provider;
        }

        /// <summary>Hands a request on to the real git repositories.</summary>
        private async Task<StandInHost.Answer> ServeTheRepositories(StandInHost.Request request)
        {
            using var client = new HttpClient();
            using var passedOn = new HttpRequestMessage(new HttpMethod(request.Method), repositories.AddressOf(request.Target.TrimStart('/')));
            if (request.Body.Length > 0)
            {
                passedOn.Content = new ByteArrayContent(request.Body);
                passedOn.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(request.Headers["Content-Type"]);
            }

            using var answer = await client.SendAsync(passedOn);
            return new StandInHost.Answer((int)answer.StatusCode, answer.Content.Headers.ContentType!.MediaType!, await answer.Content.ReadAsByteArrayAsync());
        }

        /// <summary>The time limit of a question is a timer. When it has ended, the server has answered and the download is next.</summary>
        private sealed class ClockThatTellsWhenATimerEnds : FakeTimeProvider
        {
            private readonly TaskCompletionSource ended = new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Task ATimerEnded => ended.Task;

            public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
                => new Timer(base.CreateTimer(callback, state, dueTime, period), ended);

            private sealed class Timer(ITimer timer, TaskCompletionSource ended) : ITimer
            {
                public bool Change(TimeSpan dueTime, TimeSpan period) => timer.Change(dueTime, period);

                public void Dispose()
                {
                    timer.Dispose();
                    ended.TrySetResult();
                }

                public async ValueTask DisposeAsync()
                {
                    await timer.DisposeAsync();
                    ended.TrySetResult();
                }
            }
        }
    }
}
