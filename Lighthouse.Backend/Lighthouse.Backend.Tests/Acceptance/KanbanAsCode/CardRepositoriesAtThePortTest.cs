using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json.Nodes;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application.WriteBack;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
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
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// Lighthouse as the product builds it, next to a git host on the same machine: connections over GraphQL and REST, and the
    /// refresh of a unit on the lowest level. Its access rules are on and Alex is System Admin.
    /// </summary>
    public abstract class CardRepositoriesAtThePortTest : ConnectionsAtThePortTest
    {
        protected const string TheTracker = "KANBAN_AS_CODE";

        protected const string FeaturesFile = "features/workflow.md";

        protected const string EpicsFile = "epics/workflow.md";

        private const int TheUsualUnit = 41;

        protected static readonly UnitId LowestUnit = UnitId.ForTeam(TheUsualUnit);

        protected static readonly UnitId UnitOnTheSecondLevel = new(LevelId.Portfolio, 51);

        private const string TrackersQuestion =
            "query Trackers { trackers { tracker highestPlace signInMethods { key displayName options { key displayName isSecret isOptional isAddress } } } }";

        private const string BoardsQuestion =
            "query Boards($id: Int!, $board: String!) { connection(id: $id) { boards { boards { id name } refusal { message } } board(id: $board) { board { dataRetrievalValue workItemTypes toDoStates doingStates doneStates } refusal { message } } } }";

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

        /// <param name="withTheTrackerOffered">Whether the installation offers Kanban as Code.</param>
        /// <param name="whatElseItRuns">What a scenario needs beyond the refresh of a unit on the lowest level.</param>
        protected Task GivenLighthouseRuns(bool withTheTrackerOffered, Action<IServiceCollection>? whatElseItRuns = null)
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
                whatElseItRuns?.Invoke(services);
                KeepEveryLineLogged(services);
            });
        }

        /// <summary>With units on every level and their forecasts. A refresh runs as soon as it is asked for.</summary>
        protected async Task GivenLighthouseRunsWithEveryLevel(Action<IServiceCollection>? whatElseItRuns = null)
        {
            var queue = new QueueThatRunsAtOnce();
            await GivenLighthouseRuns(withTheTrackerOffered: true, services =>
            {
                // First, because what fills a new database runs in the order it is registered, and the levels need the terms.
                whatElseItRuns?.Invoke(services);
                RegisterTheRefreshOnEveryLevel(services, queue);
            });
            queue.RunIn(TheHarness.NewScope);
        }

        protected async Task<int> GivenAConnectionTo(CardRepository repository, string branch = "")
            => await GivenAConnectionThrough(await TheWayIn(withToken: false), repository.Address, branch);

        protected async Task<int> GivenAConnectionThrough(WayIn way, string address, string branch = "")
        {
            var answer = await WhenANewConnectionIsCreated(way, address, branch);
            var id = answer["connection"]?["id"]?.GetValue<int>();
            Assert.That(id, Is.Not.Null, $"WHAT: no connection to cards that can be read was created: {answer.ToJsonString()}. WHY: without a connection no unit can show a card. HOW: create it like one to any other tracker.");
            return id!.Value;
        }

        protected async Task<int> GivenAUnitReading(int connection, string workflowFile = FeaturesFile, int number = TheUsualUnit)
        {
            await Seed(context => context.Add(new Team
            {
                Id = number,
                Name = $"Checkout {number}",
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = workflowFile,
                WorkItemTypes = [],
                ToDoStates = ["Backlog", "Next"],
                DoingStates = ["Implementation", "Verification"],
                DoneStates = ["Done"],
            }));
            return number;
        }

        protected Task GivenAUnitOnTheSecondLevelReading(int connection) => Seed(context => context.Add(new Portfolio
        {
            Id = UnitOnTheSecondLevel.Number,
            Name = "Product",
            WorkTrackingSystemConnectionId = connection,
            DataRetrievalValue = EpicsFile,
            WorkItemTypes = [],
            ToDoStates = ["Planned"],
            DoingStates = ["Open"],
            DoneStates = ["Closed"],
        }));

        protected async Task GivenTheUnitWasRefreshed(int unit)
        {
            var refresh = await WhenTheUnitIsRefreshed(unit);
            Assert.That(refresh.Succeeded, Is.True, $"The first refresh of the unit, which sets the scene, did not succeed: {refresh.Failure}");
        }

        /// <summary>The way to reach a repository over https, as the server describes it to whoever sets up a connection.</summary>
        protected async Task<WayIn> TheWayIn(bool withToken)
            => (await WaysInOffered()).Single(way => !way.IsAFolder && way.AsksForAToken == withToken);

        protected async Task<WayIn> TheWayInThroughAFolder()
        {
            var folder = (await WaysInOffered()).SingleOrDefault(way => way.IsAFolder);
            Assert.That(folder, Is.Not.Null, "WHAT: the tracker has no way in through a folder. WHY: without it nobody can connect cards that lie in a folder. HOW: offer it beside the two ways over https.");
            return folder!;
        }

        private async Task<IEnumerable<WayIn>> WaysInOffered()
        {
            var offered = TheTrackerIn(await WhenTheTrackersAreAsked());
            Assert.That(offered, Is.Not.Null, "WHAT: the list of trackers does not name Kanban as Code. WHY: an admin cannot connect a card repository without it. HOW: offer the tracker when Preview__KanbanAsCode is on.");
            return offered!["signInMethods"]!.AsArray().Select(way => TheWayInOf(way!));
        }

        // --- When ---

        protected Task<string> WhenTheTrackersAreAsked() => WhenAsked(Alex, TrackersQuestion);

        /// <summary>What the form of a unit asks: every workflow file of the repository, and what the chosen one fills in.</summary>
        protected async Task<(string Answer, JsonNode? Read)> WhenAWorkflowFileIsChosen(int connection, string file = FeaturesFile)
        {
            var answer = await WhenAsked(Alex, BoardsQuestion, new Dictionary<string, object?> { ["id"] = connection, ["board"] = file });
            return (answer, JsonNode.Parse(answer)?["data"]?["connection"]);
        }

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

        protected static string Instant(DateTime? moment) => moment?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) ?? "-";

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

        /// <summary>The clock and the draws of a forecast are pinned.</summary>
        private static void RegisterTheRefreshOnEveryLevel(IServiceCollection services, QueueThatRunsAtOnce queue)
        {
            services.AddOrganisationStructure();
            services.AddWorkItems();
            services.AddForecasting();
            services.AddPromises();
            services.AddLeafCapacity();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, new DateOnly(2026, 10, 2));

            // The installation above brings trackers of its own; here the repository is read.
            services.AddScoped<IWorkTrackingConnectorFactory, WorkTrackingConnectorFactory>();
            services.AddSingleton<IOrphanedFeatureCleanupService, OrphanedFeatureCleanupService>();
            services.AddSingleton<TeamUpdater>();
            services.AddSingleton<UpperUnitUpdater>();
            services.AddSingleton<IUpdateQueueService>(queue);
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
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

            public bool IsAFolder => Key == AuthenticationMethodKeys.KanbanAsCodeFolder;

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
}
