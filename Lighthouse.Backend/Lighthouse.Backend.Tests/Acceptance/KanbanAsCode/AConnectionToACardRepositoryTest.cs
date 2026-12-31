using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.Acceptance.ConnectionsOverGraphQl;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// A System Admin checks and creates a connection to a git repository that holds cards. The repository is a real one, served
    /// by git itself over HTTP on this machine; everything in Lighthouse is the product's own.
    /// </summary>
    [TestFixture]
    public class AConnectionToACardRepositoryTest : CardRepositoriesAtThePortTest
    {
        private const string Token = "made-up-token-of-the-card-repository";

        [SetUp]
        public Task GivenTheTrackerIsOffered() => GivenLighthouseRuns(withTheTrackerOffered: true);

        [TestCase("trunk", "", TestName = "A repository with cards on its default branch can be connected without naming a branch")]
        [TestCase("kanban", "kanban", TestName = "A repository with cards on a branch of their own can be connected by naming the branch")]
        public async Task A_repository_with_cards_can_be_connected(string cardsAreOn, string branchEntered)
        {
            var repository = Repositories.Add("backlog", defaultBranch: "trunk");
            repository.Commit("README.md", "Only code here.");
            repository.SwitchTo(cardsAreOn);
            repository.CommitABoardOfFeatures();
            repository.SwitchTo("trunk");

            var verdict = await WhenANewConnectionIsChecked(await TheWayIn(withToken: false), repository.Address, branchEntered);

            Assert.That(verdict.Code, Is.EqualTo("valid"),
                $"WHAT: the check refused a repository that can be read: {verdict.Message}. WHY: an admin can only go on when the check succeeds, and an empty branch means the default one. HOW: read the entered branch, or the default branch when none is entered, and look for a workflow file.");
        }

        private static IEnumerable<TestCaseData> RepositoriesThatCannotBeUsed()
        {
            yield return new TestCaseData((Func<GitHost, string>)(host => host.AddressOf("nowhere")), "The repository was not found, or the token has no access to it.")
                .SetArgDisplayNames("no such repository");
            yield return new TestCaseData((Func<GitHost, string>)(host => host.AddAWebPage("about-us")), "This address is not a git repository.")
                .SetArgDisplayNames("a web page");
            yield return new TestCaseData((Func<GitHost, string>)(host => host.Add("code").Commit("README.md", "Only code here.").Address), "No workflow file found in this repository.")
                .SetArgDisplayNames("no workflow file");
            yield return new TestCaseData((Func<GitHost, string>)(host => host.Add("modern", format: "sha256").CommitABoardOfFeatures().Address), "This repository uses git's SHA-256 format, which Lighthouse cannot read yet. Use a repository in the SHA-1 format.")
                .SetArgDisplayNames("SHA-256 format");
        }

        [TestCaseSource(nameof(RepositoriesThatCannotBeUsed))]
        public async Task A_repository_that_cannot_be_used_is_refused_with_the_reason_in_plain_words(Func<GitHost, string> addressOn, string reason)
        {
            var verdict = await WhenANewConnectionIsChecked(await TheWayIn(withToken: false), addressOn(Repositories));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict.Code, Is.Not.EqualTo("valid"), "WHAT: the check accepted a repository no card can be read from. WHY: the admin would find out only when a unit stays empty. HOW: refuse it.");
            Assert.That(verdict.Message, Is.EqualTo(reason), "WHAT: the refusal does not say the confirmed sentence. WHY: the admin has to know what to change. HOW: answer the sentence for this reason, never a general or technical one.");
        }

        [Test]
        public async Task A_token_is_not_sent_to_an_address_without_encryption_and_is_repeated_nowhere()
        {
            var repository = Repositories.Add("backlog").CommitABoardOfFeatures();

            var verdict = await WhenANewConnectionIsChecked(await TheWayIn(withToken: true), repository.Address, token: Token);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(verdict.Code, Is.Not.EqualTo("valid"), "WHAT: a token was accepted for an http address. WHY: anyone on the way could read it. HOW: accept a token only together with https.");
            Assert.That(verdict.Message, Is.EqualTo("An access token is only sent over https. Enter an address that starts with https://."), "WHAT: the refusal does not say the confirmed sentence. WHY: the admin has to learn that the address must be https. HOW: answer this sentence, not a general or technical one.");
            Assert.That(Repositories.Requests, Is.Empty, "WHAT: the server received a request. WHY: the token must not leave Lighthouse unencrypted, so nothing may be sent at all. HOW: judge the address before the first request.");
            Assert.That(verdict.WholeAnswer, Does.Not.Contain(Token), "WHAT: the answer repeats the token. WHY: a secret never leaves the server again. HOW: name the address only.");
            Assert.That(EverythingLogged, Has.None.Contains(Token), "WHAT: the log holds the token. WHY: logs are read and shared. HOW: never log what was entered as a secret.");
        }
    }

    /// <summary>
    /// Lighthouse as the product builds it, next to a git host on the same machine: connections over GraphQL and REST, and the
    /// refresh of a unit on the lowest level. Its access rules are on and Alex is System Admin.
    /// </summary>
    public abstract class CardRepositoriesAtThePortTest : ConnectionsAtThePortTest
    {
        protected const string TheTracker = "KANBAN_AS_CODE";

        protected const string FeaturesFile = "features/workflow.md";

        private const string TrackersQuestion =
            "query Trackers { trackers { tracker highestPlace signInMethods { key displayName options { key displayName isSecret isOptional isAddress } } } }";

        private const string CheckConnection =
            "mutation CheckConnection($connection: ConnectionToCheck!) { checkConnection(connection: $connection) { code message technicalDetails field } }";

        private const string CreateConnection =
            "mutation CreateConnection($connection: NewConnection!) { createConnection(connection: $connection) { connection { id } refusal { reason message } } }";

        protected GitHost Repositories { get; private set; } = null!;

        [SetUp]
        public void StartTheGitHost() => Repositories = GitHost.Start();

        [TearDown]
        public void StopTheGitHost() => Repositories.Dispose();

        // --- Given ---

        protected Task GivenLighthouseRuns(bool withTheTrackerOffered)
        {
            var settings = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Preview:KanbanAsCode"] = withTheTrackerOffered ? "true" : null })
                .Build();

            return GivenAccessRulesAreOn(services =>
            {
                services.AddSingleton<IConfiguration>(settings);
                services.AddSingleton(Mock.Of<IPlatformService>(platform => !platform.IsDevEnvironment));
                services.AddHttpClient();
                services.AddTrackerIntegration(settings);
                services.AddOrganisationSetup();
                RegisterTheRefreshOfAUnit(services);
                KeepEveryLineLogged(services);
            });
        }

        protected async Task<int> GivenAConnectionTo(CardRepository repository, string branch = "")
        {
            var answer = await WhenANewConnectionIsCreated(await TheWayIn(withToken: false), repository.Address, branch);
            var id = answer["connection"]?["id"]?.GetValue<int>();
            Assert.That(id, Is.Not.Null, $"WHAT: no connection to a readable repository was created: {answer.ToJsonString()}. WHY: without a connection no unit can show a card. HOW: create it like one to any other tracker.");
            return id!.Value;
        }

        protected async Task<int> GivenAUnitReading(int connection, string workflowFile = FeaturesFile)
        {
            const int Number = 41;
            await Seed(context => context.Add(new Team
            {
                Id = Number,
                Name = "Checkout",
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = workflowFile,
                WorkItemTypes = [],
                ToDoStates = ["Backlog", "Next"],
                DoingStates = ["Implementation", "Verification"],
                DoneStates = ["Done"],
            }));
            return Number;
        }

        protected async Task GivenTheUnitWasRefreshed(int unit)
        {
            var refresh = await WhenTheUnitIsRefreshed(unit);
            Assert.That(refresh.Succeeded, Is.True, $"The first refresh of the unit, which sets the scene, did not succeed: {refresh.Failure}");
        }

        /// <summary>The way to reach a repository, as the server describes it to whoever sets up a connection.</summary>
        protected async Task<WayIn> TheWayIn(bool withToken)
        {
            var offered = TheTrackerIn(await WhenTheTrackersAreAsked());
            Assert.That(offered, Is.Not.Null, "WHAT: the list of trackers does not name Kanban as Code. WHY: an admin cannot connect a card repository without it. HOW: offer the tracker when Preview__KanbanAsCode is on.");
            return offered!["signInMethods"]!.AsArray().Select(way => TheWayInOf(way!)).Single(way => way.AsksForAToken == withToken);
        }

        // --- When ---

        protected Task<string> WhenTheTrackersAreAsked() => WhenAsked(Alex, TrackersQuestion);

        protected async Task<Verdict> WhenANewConnectionIsChecked(WayIn way, string address, string branch = "", string token = "")
            => VerdictIn(await WhenAsked(Alex, CheckConnection, TheConnection(new() { ["tracker"] = TheTracker, ["signInMethod"] = way.Key, ["options"] = way.FilledIn(address, branch, token) })));

        protected async Task<Verdict> WhenAStoredConnectionIsChecked(int id, WayIn way, string address)
            => VerdictIn(await WhenAsked(Alex, CheckConnection, TheConnection(new() { ["id"] = id, ["tracker"] = TheTracker, ["signInMethod"] = way.Key, ["options"] = way.FilledIn(address) })));

        /// <summary>What creating answers: the connection, or the refusal; the whole answer when it is neither.</summary>
        protected async Task<JsonNode> WhenANewConnectionIsCreated(WayIn way, string address, string branch = "")
        {
            var answer = JsonNode.Parse(await WhenAsked(Alex, CreateConnection, TheConnection(new() { ["name"] = "Lighthouse backlog", ["tracker"] = TheTracker, ["signInMethod"] = way.Key, ["options"] = way.FilledIn(address, branch) })))!;
            return answer["data"]?["createConnection"] ?? answer;
        }

        /// <summary>The refresh the product queues for a unit, run to its end, with what the refresh history then says.</summary>
        protected async Task<Refresh> WhenTheUnitIsRefreshed(int unit)
        {
            Func<IServiceProvider, Task>? queued = null;
            var queue = new Mock<IUpdateQueueService>();
            queue
                .Setup(service => service.EnqueueUpdate(It.IsAny<UpdateType>(), It.IsAny<int>(), It.IsAny<Func<IServiceProvider, Task>>()))
                .Callback((UpdateType _, int _, Func<IServiceProvider, Task> work) => queued = work);

            using var scope = TheHarness.NewScope();
            using var updater = new TeamUpdater(
                scope.ServiceProvider.GetRequiredService<ILogger<TeamUpdater>>(),
                scope.ServiceProvider.GetRequiredService<IServiceScopeFactory>(),
                queue.Object,
                TimeProvider.System);
            updater.TriggerUpdate(unit);

            Exception? failure = null;
            try
            {
                await queued!(scope.ServiceProvider);
            }
#pragma warning disable CA1031 // the scenario observes how a refresh ends, a failure included
            catch (Exception exception)
#pragma warning restore CA1031
            {
                failure = exception;
            }

            var history = Read(context => context.RefreshLogs.Where(row => row.EntityId == unit).OrderBy(row => row.Id).Select(row => row.Success).ToList());
            return new Refresh(history.Count > 0 && history[^1], failure);
        }

        // --- Reading ---

        protected static JsonNode? TheTrackerIn(string answer)
            => JsonNode.Parse(answer)?["data"]?["trackers"]?.AsArray().SingleOrDefault(one => one!["tracker"]!.GetValue<string>() == TheTracker);

        protected static WayIn TheWayInOf(JsonNode way)
            => new(
                way["key"]!.GetValue<string>(),
                [.. way["options"]!.AsArray().Select(field => new Field(
                    field!["key"]!.GetValue<string>(),
                    field["isAddress"]!.GetValue<bool>(),
                    field["isSecret"]!.GetValue<bool>(),
                    field["isOptional"]!.GetValue<bool>()))]);

        /// <summary>One line per item the unit holds, in the order of their IDs.</summary>
        protected string[] ItemsOf(int unit)
            => Read(context => context.WorkItems.Where(item => item.TeamId == unit).OrderBy(item => item.ReferenceId).AsEnumerable()
                .Select(item => $"{item.ReferenceId} | {item.Name} | {item.Type} | {item.State} ({item.StateCategory}) | started {Instant(item.StartedDate)} | closed {Instant(item.ClosedDate)} | parent {OrDash(item.ParentReferenceId)} | tags {OrDash(string.Join(';', item.Tags))}")
                .ToArray());

        protected T Read<T>(Func<LighthouseAppContext, T> query)
        {
            using var scope = TheHarness.NewScope();
            return query(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>());
        }

        private static string Instant(DateTime? moment) => moment?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "-";

        private static string OrDash(string? text) => string.IsNullOrEmpty(text) ? "-" : text;

        private static Dictionary<string, object?> TheConnection(Dictionary<string, object?> entered) => new() { ["connection"] = entered };

        private static Verdict VerdictIn(string answer)
        {
            var verdict = JsonNode.Parse(answer)?["data"]?["checkConnection"];
            return new Verdict(verdict?["code"]?.GetValue<string>() ?? "no verdict", verdict?["message"]?.GetValue<string>() ?? answer, answer);
        }

        // --- The refresh as the product builds it; only the settings and the write-back stand in ---

        private static void RegisterTheRefreshOfAUnit(IServiceCollection services)
        {
            services.AddDefaultSizeGuess();
            services.AddWorkItemRefresh();
            services.AddSingleton<UpdateCancellationContext>();
            services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<IFeatureRepository>());
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddScoped<IRefreshLogStore, RefreshLogStore>();
            services.AddScoped<IRefreshLogService, RefreshLogService>();
            services.AddScoped<IBlockedItemService, BlockedItemService>();
            services.AddScoped<IDependencyReconciler, DependencyReconciler>();
            services.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            services.AddScoped<IDependencyDecision, DependencyDecision>();
            services.AddScoped<IDependencyRefreshReporter, DependencyRefreshReporter>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Contracts.IItemForecastReader>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());
            services.AddScoped<ITeamDataService, TeamDataService>();
            services.AddScoped<ITrackedWorkItemCount, TrackedWorkItemCount>();
            services.AddScoped(_ => SettingsAsSeeded());
            services.AddScoped(_ => NothingToWriteBack());
            services.AddScoped(_ => NothingStagedToWriteBack());
        }

        private static IAppSettingService SettingsAsSeeded()
        {
            var settings = new Mock<IAppSettingService>(MockBehavior.Strict);
            settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 });
            settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 15 });
            settings.Setup(service => service.GetRefreshLogRetentionRuns()).Returns(10);
            return settings.Object;
        }

        private static IWriteBackTriggerService NothingToWriteBack()
        {
            var trigger = new Mock<IWriteBackTriggerService>();
            trigger.Setup(service => service.ResolveWriteBackForTeam(It.IsAny<Team>(), It.IsAny<WorkTrackingSystemConnection>())).Returns([]);
            return trigger.Object;
        }

        private static IWriteBackCollector NothingStagedToWriteBack()
        {
            var collector = new Mock<IWriteBackCollector>();
            collector.Setup(service => service.FlushAsync()).ReturnsAsync([]);
            return collector.Object;
        }

        protected sealed record Verdict(string Code, string Message, string WholeAnswer);

        protected sealed record Refresh(bool Succeeded, Exception? Failure);

        protected sealed record Field(string Key, bool IsAddress, bool IsSecret, bool IsOptional);

        protected sealed record WayIn(string Key, IReadOnlyList<Field> Fields)
        {
            public bool AsksForAToken => Fields.Any(one => one.IsSecret);

            public Dictionary<string, object?>[] FilledIn(string address, string branch = "", string token = "")
                => [.. Fields.Select(field => new Dictionary<string, object?>
                {
                    ["key"] = field.Key,
                    ["value"] = ValueOf(field, address, branch, token),
                    ["isSecret"] = field.IsSecret,
                    ["isOptional"] = field.IsOptional,
                })];

            // The branch is the only field that is neither the address nor the secret.
            private static string ValueOf(Field field, string address, string branch, string token)
            {
                if (field.IsAddress)
                {
                    return address;
                }

                return field.IsSecret ? token : branch;
            }
        }
    }

    /// <summary>
    /// Serves throwaway git repositories over HTTP on this machine, the way a git host does: git itself answers, and this only
    /// carries the bytes. It counts every request, so a scenario can say that none arrived.
    /// </summary>
    public sealed class GitHost : IDisposable
    {
        private readonly string folder = Directory.CreateTempSubdirectory("card-repositories-").FullName;

        private readonly ConcurrentQueue<string> requests = new();

        private readonly ConcurrentDictionary<string, byte> webPages = new(StringComparer.Ordinal);

        private readonly HttpListener listener;

        private readonly string baseAddress;

        private GitHost(HttpListener listener, string baseAddress)
        {
            this.listener = listener;
            this.baseAddress = baseAddress;
            File.WriteAllText(NoSettings, string.Empty);
        }

        public IReadOnlyCollection<string> Requests => requests;

        /// <summary>From now on every request is answered as for a repository that is not there.</summary>
        public bool RefusesEverything { get; set; }

        private string NoSettings => Path.Combine(folder, "no-git-settings");

        public static GitHost Start()
        {
            var baseAddress = $"http://127.0.0.1:{AFreePort().ToString(CultureInfo.InvariantCulture)}/";
            var listener = new HttpListener();
            listener.Prefixes.Add(baseAddress);
            listener.Start();

            var host = new GitHost(listener, baseAddress);
            _ = Task.Run(host.Serve);
            return host;
        }

        public string AddressOf(string name) => baseAddress + name;

        public string AddAWebPage(string name)
        {
            webPages[name] = 0;
            return AddressOf(name);
        }

        public CardRepository Add(string name, string defaultBranch = "main", string format = "sha1")
        {
            var directory = Directory.CreateDirectory(Path.Combine(folder, name)).FullName;
            return new CardRepository(AddressOf(name), directory, NoSettings, defaultBranch, format);
        }

        public void Dispose()
        {
            listener.Close();

            // Git writes its objects read-only, and Windows deletes no read-only file.
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(folder, recursive: true);
        }

        internal static async Task<byte[]> Git(string directory, string noSettings, Stream? input, string? protocol, params string[] arguments)
        {
            var start = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = directory,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            // Nothing of whoever runs the tests may change what git does here.
            start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
            start.Environment["GIT_CONFIG_GLOBAL"] = noSettings;
            start.Environment["GIT_AUTHOR_NAME"] = start.Environment["GIT_COMMITTER_NAME"] = "Alex Chen";
            start.Environment["GIT_AUTHOR_EMAIL"] = start.Environment["GIT_COMMITTER_EMAIL"] = "alex@example.test";
            start.Environment.Remove("GIT_DIR");
            start.Environment.Remove("GIT_WORK_TREE");
            start.Environment.Remove("GIT_INDEX_FILE");
            if (protocol is not null)
            {
                start.Environment["GIT_PROTOCOL"] = protocol;
            }

            using var git = Process.Start(start) ?? throw new InvalidOperationException("git could not be started.");
            using var output = new MemoryStream();
            var reading = git.StandardOutput.BaseStream.CopyToAsync(output);
            var complaints = git.StandardError.ReadToEndAsync();
            if (input is not null)
            {
                await input.CopyToAsync(git.StandardInput.BaseStream);
            }

            git.StandardInput.Close();
            await reading;
            await git.WaitForExitAsync();
            return git.ExitCode == 0
                ? output.ToArray()
                : throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {await complaints}");
        }

        private static int AFreePort()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            return ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        private async Task Serve()
        {
            while (true)
            {
                HttpListenerContext context;
                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                {
                    return;
                }

                _ = Task.Run(() => Answer(context));
            }
        }

        private async Task Answer(HttpListenerContext context)
        {
            try
            {
                var asked = context.Request.Url!;
                requests.Enqueue($"{context.Request.HttpMethod} {asked.PathAndQuery}");
                var (status, type, body) = await AnswerTo(context.Request, asked);
                context.Response.StatusCode = status;
                context.Response.ContentType = type;
                context.Response.ContentLength64 = body.Length;
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
            catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException or IOException)
            {
                // The caller left, the scenario is over, or git refused what it was asked: the caller sees a broken answer.
                context.Response.Abort();
            }
        }

        private async Task<(int Status, string Type, byte[] Body)> AnswerTo(HttpListenerRequest request, Uri asked)
        {
            var parts = asked.AbsolutePath.Trim('/').Split('/', 2);
            var directory = Path.Combine(folder, parts[0]);
            var service = parts.Length > 1 ? parts[1] : string.Empty;

            if (webPages.ContainsKey(parts[0]))
            {
                return (200, "text/html", Encoding.UTF8.GetBytes("<html><body>About us</body></html>"));
            }

            if (RefusesEverything || parts[0].Length == 0 || !Directory.Exists(directory))
            {
                return (404, "text/plain", Encoding.UTF8.GetBytes("Not found"));
            }

            var protocol = request.Headers["Git-Protocol"];
            if (service == "info/refs" && asked.Query.Contains("service=git-upload-pack", StringComparison.Ordinal))
            {
                var branches = await Git(directory, NoSettings, null, protocol, "upload-pack", "--stateless-rpc", "--advertise-refs", directory);
                return (200, "application/x-git-upload-pack-advertisement", [.. Encoding.ASCII.GetBytes("001e# service=git-upload-pack\n0000"), .. branches]);
            }

            if (service == "git-upload-pack")
            {
                await using var sent = request.Headers["Content-Encoding"] == "gzip" ? new GZipStream(request.InputStream, CompressionMode.Decompress) : request.InputStream;
                return (200, "application/x-git-upload-pack-result", await Git(directory, NoSettings, sent, protocol, "upload-pack", "--stateless-rpc", directory));
            }

            return (404, "text/plain", Encoding.UTF8.GetBytes("Not found"));
        }
    }

    /// <summary>One throwaway repository. Every change is a commit, because Lighthouse reads commits and not files.</summary>
    public sealed class CardRepository
    {
        public const string FeaturesWorkflow =
            """
            ---
            key: LH1
            states:
              - { id: backlog, name: Backlog, category: todo }
              - { id: next, name: Next, category: todo }
              - { id: parked, name: Parked, category: todo, retired: true }
              - { id: implementation, name: Implementation, category: doing }
              - { id: verification, name: Verification, category: doing }
              - { id: done, name: Done, category: done }
            sle: { days: 2, probability: 85 }
            ---

            ## How we control WIP

            At most 3 items in Implementation and Verification together.

            ## Policies

            Done: it is released.
            """;

        private readonly string directory;

        private readonly string noSettings;

        internal CardRepository(string address, string directory, string noSettings, string defaultBranch, string format)
        {
            Address = address;
            this.directory = directory;
            this.noSettings = noSettings;
            Git("init", "--quiet", $"--initial-branch={defaultBranch}", $"--object-format={format}");
        }

        public string Address { get; }

        /// <summary>A workflow file with one card, enough for a connection.</summary>
        public CardRepository CommitABoardOfFeatures()
            => Commit("features/workflow.md", FeaturesWorkflow)
                .CommitCard("LH1-1", "Export a report", "backlog", ["backlog 2026-09-01T08:00:00Z"]);

        /// <summary>A card in the folder of the features. Each move is the state it went to and when.</summary>
        public CardRepository CommitCard(string id, string title, string status, string[] moves, params string[] moreFields)
            => Commit($"features/cards/{id}.md", ACard(id, title, status, moves, moreFields));

        public CardRepository Commit(string path, string content)
        {
            var file = Path.Combine([directory, .. path.Split('/')]);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content.ReplaceLineEndings("\n"));
            return CommitAll($"Write {path}");
        }

        public CardRepository Remove(string path)
        {
            Git("rm", "-r", "--quiet", path);
            return CommitAll($"Remove {path}");
        }

        public void SwitchTo(string branch) => Git("switch", "--quiet", BranchExists(branch) ? "--no-guess" : "--create", branch);

        public static string ACard(string id, string title, string status, string[] moves, params string[] moreFields)
        {
            var transitions = moves.Select(move => move.Split(' ')).Select(move => $"  - {{ to: {move[0]}, at: {move[1]} }}");
            return string.Join('\n', ["---", $"id: {id}", $"title: {title}", $"status: {status}", .. moreFields, "transitions:", .. transitions, "---", "", "What we want and why.", ""]);
        }

        private bool BranchExists(string branch)
            => Encoding.UTF8.GetString(Git("branch", "--list", branch)).Length > 0;

        private CardRepository CommitAll(string message)
        {
            Git("add", "--all");
            Git("commit", "--quiet", "--message", message);
            return this;
        }

        private byte[] Git(params string[] arguments) => GitHost.Git(directory, noSettings, null, null, arguments).GetAwaiter().GetResult();
    }
}
