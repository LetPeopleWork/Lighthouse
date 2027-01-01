using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using Lighthouse.Backend.Tests.Acceptance.KanbanAsCode;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Logging;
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

        private static readonly TimeSpan MuchLongerThanAnyRead = TimeSpan.FromSeconds(60);

        private GitHost repositories = null!;

        private CapturedLogMessages log = null!;

        private string temporaryFolder = null!;

        [SetUp]
        public void StartTheGitHost()
        {
            repositories = GitHost.Start();
            log = new CapturedLogMessages();
            temporaryFolder = Directory.CreateTempSubdirectory("card-reader-test-").FullName;
        }

        [TearDown]
        public void NothingIsLeftBehind()
        {
            repositories.Dispose();
            var left = Directory.GetFileSystemEntries(temporaryFolder);
            Directory.Delete(temporaryFolder, recursive: true);
            Assert.That(left, Is.Empty, "However a read ends, its temporary folder must be deleted.");
        }

        [Test]
        public async Task TheFilesOfTheNewestCommit_AreRead()
        {
            var repository = repositories.Add("backlog")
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
        public void ARepositoryInTheNewerFormat_IsRefusedWithWhatToDo()
        {
            var repository = repositories.Add("backlog", format: "sha256").Commit("README.md", "Text.");

            AssertRefused(() => Read(repository.Address), "This repository uses git's SHA-256 format, which Lighthouse cannot read yet. Use a repository in the SHA-1 format.");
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
            Assert.That(host.Requests.Select(request => request.Headers.GetValueOrDefault("Authorization")), Is.EqualTo((string[])[expected, expected]));
            ThenNoSecretIsLogged();
        }

        private static readonly TestCaseData[] AnswersThatEndARead =
        [
            new TestCaseData(401, NotFoundOrNoAccess),
            new TestCaseData(403, NotFoundOrNoAccess),
            new TestCaseData(404, NotFoundOrNoAccess),
            new TestCaseData(200, "This address is not a git repository."),
            new TestCaseData(503, "The server 127.0.0.1 answered with the error 503. Try again later."),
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

        private static readonly TestCaseData[] Redirects =
        [
            new TestCaseData("https://git.example.test/acme/cards.git/info/refs?service=git-upload-pack", "The repository has another address now. Enter https://git.example.test/acme/cards.git instead.").SetArgDisplayNames("to the new address"),
            new TestCaseData($"https://alex:{Token}@git.example.test:8443/cards/info/refs?private_token={Token}#{Token}", "The repository has another address now. Enter https://git.example.test:8443/cards instead.").SetArgDisplayNames("to an address with secrets in it"),
            new TestCaseData("http://git.example.test/acme/cards.git/info/refs", NotFoundOrNoAccess).SetArgDisplayNames("to an address without encryption"),
            new TestCaseData("https://git.example.test/sign-in?back=/info/refs", NotFoundOrNoAccess).SetArgDisplayNames("to a sign-in page"),
            new TestCaseData("/backlog/info/refs?again=1", NotFoundOrNoAccess).SetArgDisplayNames("to itself"),
            new TestCaseData("/moved/info/refs", "The repository has another address now. Enter {host}/moved instead.").SetArgDisplayNames("to another path of the same server"),
        ];

        [TestCaseSource(nameof(Redirects))]
        public void ARedirect_IsNotFollowedAndNamesTheNewAddressWithoutSecrets(string location, string message)
        {
            using var host = StandInHost.OverHttps(_ => StandInHost.Answer.RedirectTo(location));

            using var _ = Assert.EnterMultipleScope();
            AssertRefused(() => Read($"{host.Address}/backlog", token: Token, trusted: [host]), message.Replace("{host}", host.Address, StringComparison.Ordinal));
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
        public void AServerThatStaysSilent_IsLeftAtTheTimeLimit()
        {
            using var host = StandInHost.Silent();

            AssertRefused(() => Read($"{host.Address}/backlog", longest: TimeSpan.FromSeconds(0.5)), $"Reading the repository was not finished after 0.5 seconds, so Lighthouse stopped. {TheWayOut}");
        }

        [Test]
        public void AServerThatStopsInTheMiddle_IsLeftAtTheTimeLimit()
        {
            using var host = StandInHost.OverHttps(async request => await ServeTheRepositories(request) with { StopsAfter = request.Method == "POST" ? 40 : null });
            repositories.Add("backlog").Commit("LH1-1.md", "Text.");

            using var _ = Assert.EnterMultipleScope();
            AssertRefused(() => Read($"{host.Address}/backlog", trusted: [host], longest: TimeSpan.FromSeconds(2)), $"Reading the repository was not finished after 2 seconds, so Lighthouse stopped. {TheWayOut}");
            Assert.That(host.Requests, Has.Count.EqualTo(2));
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
            var clock = Stopwatch.StartNew();
            var reading = Read($"{host.Address}/backlog", cancellationToken: cancelled.Token);

            await Eventually(() => host.Requests.Count == 1);
            await cancelled.CancelAsync();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(async () => await reading, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(clock.Elapsed, Is.LessThan(MuchLongerThanAnyRead / 2));
        }

        [Test]
        public void ADownloadAboveTheLimit_IsStopped()
        {
            var bytes = new byte[300_000];
            new Random(1).NextBytes(bytes);
            var repository = repositories.Add("backlog").Commit("noise.txt", Convert.ToBase64String(bytes));

            AssertRefused(() => Read(repository.Address, mostBytes: 200_000), $"The repository is larger than 0.2 MB, so Lighthouse stopped. {TheWayOut}");
        }

        [Test]
        public void ASmallDownloadThatHoldsFarMoreThanTheLimit_IsStoppedToo()
        {
            var repository = repositories.Add("backlog").Commit("a.md", new string('x', 900_000)).Commit("b.md", new string('x', 900_000));

            AssertRefused(() => Read(repository.Address, mostBytes: 1_000_000), $"The repository is larger than 1 MB, so Lighthouse stopped. {TheWayOut}");
        }

        [Test]
        public void AnAnswerThatIsNotGit_IsRefusedInPlainWords()
        {
            using var host = StandInHost.OverHttps(_ => new StandInHost.Answer(200, "application/x-git-upload-pack-advertisement", Encoding.UTF8.GetBytes($"Not git at all: {Token}")));

            AssertRefused(() => Read($"{host.Address}/backlog", trusted: [host]), "The repository could not be read, because the server did not answer the way git expects.");
        }

        [Test]
        public void AServerWithoutAPlaceForTemporaryFiles_SaysSoAndLogsTheFolder()
        {
            var repository = repositories.Add("backlog").Commit("LH1-1.md", "Text.");
            var aFile = Path.GetTempFileName();
            try
            {
                using var _ = Assert.EnterMultipleScope();
                AssertRefused(() => Read(repository.Address, readIn: aFile), "The server cannot write to its folder for temporary files, which Lighthouse needs to read a repository. The log of Lighthouse names the folder.");
                Assert.That(log.WarningsAsWritten, Has.One.Contains(aFile));
            }
            finally
            {
                File.Delete(aFile);
            }
        }

        private static IEnumerable<string> PathsOf(CardRepositoryFiles files) => files.MarkdownFiles.Select(file => file.Path);

        private static void AssertRefused(Func<Task> read, string message)
            => Assert.That(read, Throws.TypeOf<KanbanAsCodeReadException>().With.Message.EqualTo(message));

        private static async Task Eventually(Func<bool> happened)
        {
            for (var tries = 0; tries < 500 && !happened(); tries++)
            {
                await Task.Delay(10);
            }

            Assert.That(happened(), Is.True, "The server never got a request.");
        }

        private void ThenNoSecretIsLogged()
        {
            log.AssertNothingLoggedMatching(Token);
            log.AssertNothingLoggedMatching(Convert.ToBase64String(Encoding.UTF8.GetBytes($"x-access-token:{Token}")));
        }

        private async Task<CardRepositoryFiles> Read(
            string address,
            string branch = "",
            string? token = null,
            StandInHost[]? trusted = null,
            TimeSpan? longest = null,
            long mostBytes = 200_000_000,
            string? readIn = null,
            CancellationToken cancellationToken = default)
        {
            var services = new ServiceCollection();
            services.AddLogging(logging => logging
                .SetMinimumLevel(LogLevel.Trace)
                .AddSerilog(new LoggerConfiguration().MinimumLevel.Verbose().WriteTo.Sink(log).CreateLogger(), dispose: true));
            services.AddCardRepositoryReader();
            services.AddSingleton(new CardRepositoryReadSettings(longest ?? MuchLongerThanAnyRead, mostBytes, readIn ?? temporaryFolder));
            if (trusted is not null)
            {
                services.Configure<HttpClientFactoryOptions>(GitCardRepositoryReader.HttpClientName, options => options.HttpMessageHandlerBuilderActions.Add(
                    handler => ((SocketsHttpHandler)handler.PrimaryHandler).SslOptions.RemoteCertificateValidationCallback = (_, shown, _, _) => Array.Exists(trusted, host => host.Made(shown))));
            }

            await using var provider = services.BuildServiceProvider();
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<GitCardRepositoryReaderTest>>().LogTrace("The test hears every line, this one too.");
            return await provider.GetRequiredService<ICardRepositoryReader>().ReadAsync(CardRepositoryAddress.From(address, token), branch, cancellationToken);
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
    }
}
