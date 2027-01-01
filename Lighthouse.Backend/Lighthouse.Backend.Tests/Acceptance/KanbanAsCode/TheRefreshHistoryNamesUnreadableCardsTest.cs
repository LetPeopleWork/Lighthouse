using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// A card with a mistake keeps its item, which is then out of date. So the refresh history says which cards could not be
    /// read and why, for a unit on any level, until they are repaired.
    /// </summary>
    [TestFixture]
    public class TheRefreshHistoryNamesUnreadableCardsTest : CardRepositoriesAtThePortTest
    {
        private const string EpicsFile = "epics/workflow.md";

        private const string ALaterMoveIsMissing = "status differs from its last move";

        private static readonly UnitId LowestUnit = UnitId.ForTeam(41);

        private static readonly UnitId UnitAbove = new(LevelId.Portfolio, 51);

        private static readonly string[] BothCardsOfEachUnit =
        [
            $"Checkout 41: CardsCouldNotBeRead, no setting, LH1-12 ({ALaterMoveIsMissing}), LH1-40 (no title)",
            $"Product: CardsCouldNotBeRead, no setting, EP-3 (no title), EP-7 ({ALaterMoveIsMissing})",
        ];

        private static readonly string[] NothingForEitherUnit = ["Checkout 41: nothing to say", "Product: nothing to say"];

        private static readonly JsonSerializerOptions AsTheBrowserGetsIt = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

        private CardRepository repository = null!;

        [SetUp]
        public async Task GivenLighthouseRunsWithEveryLevel()
        {
            var queue = new QueueThatRunsAtOnce();
            await GivenLighthouseRuns(withTheTrackerOffered: true, services => RegisterEveryLevel(services, queue));
            queue.RunIn(TheHarness.NewScope);
        }

        [Test]
        public async Task The_refresh_history_names_each_card_that_could_not_be_read_with_its_reason_on_every_level()
        {
            await GivenAUnitOnTwoLevelsWithTwoBrokenCardsEach();

            WhenBothUnitsAreRefreshed();

            Assert.That(WhatTheRefreshHistorySays(), Is.EqualTo(BothCardsOfEachUnit),
                "WHAT: the refresh history does not name exactly the cards that could not be read. WHY: their items are out of date, and only the log says so, which a person who uses Lighthouse does not read. HOW: record one finding for each refresh with every such card and its reason, on every level, and name no setting, because none is wrong.");
        }

        [Test]
        public async Task Once_the_cards_are_repaired_the_refresh_history_says_nothing_about_them()
        {
            await GivenAUnitOnTwoLevelsWithTwoBrokenCardsEach();
            WhenBothUnitsAreRefreshed();
            Assert.That(WhatTheRefreshHistorySays(), Is.EqualTo(BothCardsOfEachUnit), "The first refresh, which sets the scene, did not name the broken cards.");
            GivenTheCardsAreRepaired();

            WhenBothUnitsAreRefreshed();

            Assert.That(WhatTheRefreshHistorySays(), Is.EqualTo(NothingForEitherUnit),
                "WHAT: the refresh history still speaks of unreadable cards. WHY: a person would look for a mistake that is no longer there. HOW: record no finding when every card can be read, not one with no cards.");
        }

        [Test]
        public async Task A_finding_about_a_setting_that_an_older_release_stored_is_still_told_in_full()
        {
            await GivenAnOlderReleaseStored("""[{"kind":"ParentSourceMatchedNothing","setting":"ParentOverrideField","named":"Epic Name","seen":[]}]""");

            var history = WhenTheRefreshHistoryIsOpened();

            Assert.That(history.Single()["latestFullRunFindings"]?.ToJsonString(),
                Is.EqualTo("""[{"kind":"ParentSourceMatchedNothing","setting":"ParentOverrideField","named":"Epic Name","seen":[],"hadANextSource":false}]"""),
                "WHAT: a finding stored by an older release is lost or reads differently. WHY: the refresh history is kept over an update, and an open browser of the older release still reads the answer. HOW: keep the kind, the setting and the names of every finding about a setting as they are.");
        }

        // --- Given ---

        private async Task GivenAUnitOnTwoLevelsWithTwoBrokenCardsEach()
        {
            repository = Repositories.Add("backlog")
                .Commit(EpicsFile, "---\nkey: EP\nstates:\n  - { id: planned, name: Planned, category: todo }\n  - { id: open, name: Open, category: doing }\nsle: { days: 30, probability: 85 }\n---\n\nOne at a time.\n")
                .Commit("epics/cards/EP-1.md", CardRepository.ACard("EP-1", "Reporting", "planned", ["planned 2026-08-01T08:00:00Z"]))
                .Commit("epics/cards/EP-3.md", CardRepository.ACard("EP-3", "", "planned", ["planned 2026-08-01T08:00:00Z"]))
                .Commit("epics/cards/EP-7.md", CardRepository.ACard("EP-7", "Search", "open", ["planned 2026-08-02T08:00:00Z"]))
                .Commit(FeaturesFile, CardRepository.FeaturesWorkflow)
                .CommitCard("LH1-1", "Export a report", "backlog", ["backlog 2026-09-01T08:00:00Z"])
                .CommitCard("LH1-12", "Share a report", "done", ["backlog 2026-09-02T08:00:00Z"])
                .CommitCard("LH1-40", "", "next", ["next 2026-09-03T08:00:00Z"]);
            var connection = await GivenAConnectionTo(repository);
            await GivenAUnitReading(connection, number: LowestUnit.Number);
            await Seed(context => context.Add(new Portfolio
            {
                Id = UnitAbove.Number,
                Name = "Product",
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = EpicsFile,
                WorkItemTypes = [],
                ToDoStates = ["Planned"],
                DoingStates = ["Open"],
                DoneStates = ["Closed"],
            }));
        }

        private void GivenTheCardsAreRepaired()
            => repository
                .Commit("epics/cards/EP-3.md", CardRepository.ACard("EP-3", "Login", "planned", ["planned 2026-08-01T08:00:00Z"]))
                .Commit("epics/cards/EP-7.md", CardRepository.ACard("EP-7", "Search", "planned", ["planned 2026-08-02T08:00:00Z"]))
                .CommitCard("LH1-12", "Share a report", "backlog", ["backlog 2026-09-02T08:00:00Z"])
                .CommitCard("LH1-40", "Print a report", "next", ["next 2026-09-03T08:00:00Z"]);

        private async Task GivenAnOlderReleaseStored(string findings)
        {
            await Seed(context => context.Add(new RefreshLog
            {
                Type = RefreshType.Portfolio,
                EntityId = UnitAbove.Number,
                EntityName = "Product",
                Mode = SyncMode.Full,
                ExecutedAt = new DateTime(2026, 9, 1, 9, 0, 0, DateTimeKind.Utc),
                Success = true,
            }));
            Read(context => context.Database.ExecuteSqlRaw("""UPDATE "RefreshLogs" SET "Findings" = {0}""", findings));
        }

        // --- When ---

        private void WhenBothUnitsAreRefreshed()
        {
            using var scope = TheHarness.NewScope();
            var refresh = scope.ServiceProvider.GetRequiredService<IUnitRefresh>();
            refresh.TriggerUpdate(LowestUnit);
            refresh.TriggerUpdate(UnitAbove);
        }

        /// <summary>The rows the refresh history answers, as the browser gets them.</summary>
        private List<JsonObject> WhenTheRefreshHistoryIsOpened()
        {
            using var scope = TheHarness.NewScope();
            var history = scope.ServiceProvider.GetRequiredService<IRefreshLogService>().GetRefreshHistory();
            return [.. JsonSerializer.SerializeToNode(RefreshLogDto.ListFor(history), AsTheBrowserGetsIt)!.AsArray().Select(row => row!.AsObject())];
        }

        // --- Reading ---

        /// <summary>One line per unit: what its newest complete refresh has to say. A unit without such a refresh has no line.</summary>
        private string[] WhatTheRefreshHistorySays()
            => [.. WhenTheRefreshHistoryIsOpened()
                .Where(row => row["latestFullRunFindings"] is not null)
                .Select(row => $"{row["entityName"]}: {string.Join("; ", row["latestFullRunFindings"]!.AsArray().Select(AsOneLine).DefaultIfEmpty("nothing to say"))}")
                .Distinct()
                .Order(StringComparer.Ordinal)];

        private static string AsOneLine(JsonNode? finding)
            => $"{finding!["kind"]}, {finding["setting"]?.ToString() ?? "no setting"}, {string.Join(", ", finding["seen"]!.AsArray())}";

        // --- Every level as the product builds it; the clock and the draws of a forecast are pinned ---

        private static void RegisterEveryLevel(IServiceCollection services, QueueThatRunsAtOnce queue)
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
    }
}
