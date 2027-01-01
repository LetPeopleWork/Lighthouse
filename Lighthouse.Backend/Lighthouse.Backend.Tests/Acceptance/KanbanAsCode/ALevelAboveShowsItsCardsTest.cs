using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.API.Helpers;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Validation;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.KanbanAsCode
{
    /// <summary>
    /// One repository holds the cards of three levels: features, the epics they belong to and the initiatives above those. Each
    /// level has a workflow file of its own, and a card names the card above it as its parent. A unit on any level reads the
    /// file of its level, and the work of the lowest level counts all the way up.
    /// </summary>
    [TestFixture]
    public class ALevelAboveShowsItsCardsTest : CardRepositoriesAtThePortTest
    {
        private const string EpicsFile = "epics/workflow.md";

        private const string InitiativesFile = "initiatives/workflow.md";

        private const string BrokenFile = "initiatives/broken/workflow.md";

        private const int ThirdPlace = 3;

        private const string Reporting = "EP-1 | Reporting | Open (Doing) | started 2026-08-10 08:00 | closed - | parent IN-1 | 2 of 3 cards left | forecast";

        private const string Search = "EP-2 | Search | Planned (ToDo) | started - | closed - | parent IN-1 | 1 of 1 cards left | forecast";

        private const string Login = "EP-3 | Login | Closed (Done) | started 2026-08-03 08:00 | closed 2026-09-22 17:00 | parent IN-1 | 0 of 1 cards left | no forecast";

        private static readonly UnitId LowestUnit = UnitId.ForTeam(41);

        private static readonly UnitId MiddleUnit = new(LevelId.Portfolio, 51);

        private static readonly string[] TheEpics = [Reporting, Search, Login];

        private static readonly string[] TheEpicsWithoutSearch = [Reporting, Login];

        private static readonly string[] TheInitiatives =
        [
            "IN-1 | Grow abroad | Running (Doing) | started 2026-08-03 08:00 | closed - | EP-1, EP-2, EP-3 below, 1 done | 5 cards on the lowest level | forecast",
            "IN-2 | Cut costs | Planned (ToDo) | started - | closed - | nothing below, 0 done | 0 cards on the lowest level | no forecast",
        ];

        private CardRepository repository = null!;

        private int connection;

        [SetUp]
        public async Task GivenThreeLevelsWhoseCardsAreInOneRepository()
        {
            var queue = new QueueThatRunsAtOnce();
            await GivenLighthouseRuns(withTheTrackerOffered: true, services => RegisterEveryLevel(services, queue));
            queue.RunIn(TheHarness.NewScope);
            await GivenThreeLevels();

            repository = Repositories.Add("backlog")
                .Commit(InitiativesFile, AWorkflow("IN", "{ id: planned, name: Planned, category: todo }", "{ id: running, name: Running, category: doing }"))
                .Commit("initiatives/cards/IN-1.md", CardRepository.ACard("IN-1", "Grow abroad", "running", ["planned 2026-07-01T08:00:00Z", "running 2026-08-03T08:00:00Z"]))
                .Commit("initiatives/cards/IN-2.md", CardRepository.ACard("IN-2", "Cut costs", "planned", ["planned 2026-07-01T08:00:00Z"]))
                .Commit(EpicsFile, AWorkflow("EP", "{ id: planned, name: Planned, category: todo }", "{ id: open, name: Open, category: doing }", "{ id: closed, name: Closed, category: done }"))
                .Commit("epics/cards/EP-1.md", CardRepository.ACard("EP-1", "Reporting", "open", ["planned 2026-08-01T08:00:00Z", "open 2026-08-10T08:00:00Z"], "parent: IN-1"))
                .Commit("epics/cards/EP-2.md", CardRepository.ACard("EP-2", "Search", "planned", ["planned 2026-08-02T08:00:00Z"], "parent: IN-1"))
                .Commit("epics/cards/EP-3.md", CardRepository.ACard("EP-3", "Login", "closed", ["open 2026-08-03T08:00:00Z", "closed 2026-09-22T17:00:00Z"], "parent: IN-1"))
                .Commit(FeaturesFile, CardRepository.FeaturesWorkflow)
                .CommitCard("LH1-1", "Export a report", "done", ["implementation 2026-09-10T08:00:00Z", "done 2026-09-15T16:00:00Z"], "parent: EP-1")
                .CommitCard("LH1-2", "Share a report", "implementation", ["next 2026-09-10T08:00:00Z", "implementation 2026-09-21T08:00:00Z"], "parent: EP-1")
                .CommitCard("LH1-3", "Print a report", "next", ["next 2026-09-11T08:00:00Z"], "parent: EP-1")
                .CommitCard("LH1-4", "Search by name", "backlog", ["backlog 2026-09-12T08:00:00Z"], "parent: EP-2")
                .CommitCard("LH1-5", "Stay signed in", "done", ["implementation 2026-09-14T08:00:00Z", "done 2026-09-22T16:00:00Z"], "parent: EP-3");
            connection = await GivenAConnectionTo(repository);
        }

        [Test]
        public async Task A_unit_on_the_middle_level_shows_its_cards_with_what_is_left_below_each_and_a_forecast()
        {
            await GivenTheLowestUnitIsRefreshed();
            await GivenTheMiddleUnit();

            var failure = WhenItIsRefreshed(MiddleUnit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(failure, Is.Null, "WHAT: the refresh of a unit above the lowest level failed. WHY: its cards are in the repository like those of the lowest level. HOW: read the workflow file the unit names, whatever level the unit is on.");
            Assert.That(await TheItemsOfTheMiddleUnit(), Is.EqualTo(TheEpics),
                "WHAT: the unit does not show its cards with the work below them. WHY: what is left below a card is what its forecast is worked out from. HOW: store each card with its parent and the dates its moves give, count the cards below that name it, and forecast the rest.");
        }

        [Test]
        public async Task A_unit_on_the_top_level_shows_its_cards_with_the_cards_of_the_middle_level_below_them()
        {
            await GivenTheLowestUnitIsRefreshed();
            await GivenTheMiddleUnitIsRefreshed();
            var setUp = await WhenAUnitIsSetUp(ThirdPlace, InitiativesFile);
            Assert.That(setUp.Number, Is.Not.Null, $"WHAT: no unit on the third level can read the cards: {setUp}. WHY: an organisation can have more than two levels, and every one of them can keep its cards in the repository. HOW: offer the connection on every level, not only on the one above the lowest.");
            var topUnit = new UnitId(LevelId.FromNumber(ThirdPlace), setUp.Number!.Value);

            var failure = WhenItIsRefreshed(topUnit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(failure, Is.Null, "WHAT: the refresh of a unit on the third level failed. WHY: no level is special. HOW: read the workflow file the unit names, whatever level the unit is on.");
            Assert.That(await TheItemsOfTheTopUnit(topUnit), Is.EqualTo(TheInitiatives),
                "WHAT: the top level does not show its cards with those of the level below. WHY: a card names its parent on every level, so the work of the lowest level counts all the way up. HOW: store the parent of a card and the dates its moves give on every level, and work out a card from the level right below it.");
        }

        [Test]
        public async Task A_card_whose_parent_is_not_there_counts_for_its_own_unit_only()
        {
            repository
                .CommitCard("LH1-6", "Lost feature", "next", ["next 2026-09-12T08:00:00Z"], "parent: EP-9")
                .Commit("epics/cards/EP-4.md", CardRepository.ACard("EP-4", "Lost epic", "planned", ["planned 2026-08-02T08:00:00Z"], "parent: IN-9"));
            await GivenTheLowestUnitIsRefreshed();
            await GivenTheMiddleUnit();

            var failure = WhenItIsRefreshed(MiddleUnit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(failure, Is.Null, "WHAT: a parent that is not there stops the refresh. WHY: the card above may be written later or be deleted, and the other cards are fine. HOW: keep the parent as the card says it, and look for no file.");
            Assert.That(ItemsOf(LowestUnit.Number), Has.One.StartsWith("LH1-6 |").And.One.Contains("| parent EP-9 |"),
                "WHAT: a card of the lowest level is missing because its parent is. WHY: it is still work of its unit. HOW: store it like any other card.");
            Assert.That(await TheItemsOfTheMiddleUnit(), Is.EqualTo([.. TheEpics, "EP-4 | Lost epic | Planned (ToDo) | started - | closed - | parent IN-9 | 0 of 0 cards left | no forecast"]),
                "WHAT: a card without its parent is missing, or is counted below another card. WHY: it belongs to its own unit and to nothing else. HOW: store it with the parent it names, and count a card only below the one it names.");
        }

        [Test]
        public async Task An_item_of_a_level_above_stays_while_its_card_cannot_be_read_and_leaves_when_its_card_is_gone()
        {
            await GivenTheLowestUnitIsRefreshed();
            await GivenTheMiddleUnitIsRefreshed();
            repository
                .Commit("epics/cards/EP-1.md", CardRepository.ACard("EP-1", "Reporting", "closed", ["open 2026-08-10T08:00:00Z"], "parent: IN-1"))
                .Remove("epics/cards/EP-2.md");

            WhenItIsRefreshed(MiddleUnit);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(await TheItemsOfTheMiddleUnit(), Is.EqualTo(TheEpicsWithoutSearch),
                "WHAT: a mistake in one card changed the wrong items. WHY: an item that is removed loses its history and the work below it, and an item whose card is gone would stay open for ever. HOW: keep the item of a card that cannot be read as it is, and remove the one whose card is gone.");
            Assert.That(EverythingLogged, Has.Some.Contains("EP-1 (status differs from its last move)"),
                "WHAT: nothing says which card could not be read. WHY: its item is out of date until somebody repairs the card. HOW: log it with its reason, as on the lowest level.");
        }

        [TestCase(2, EpicsFile, TestName = "The connection is offered for a unit on the second level")]
        [TestCase(ThirdPlace, InitiativesFile, TestName = "The connection is offered for a unit on the third level")]
        public async Task The_connection_is_offered_for_a_unit_on_every_level_above(int place, string file)
        {
            var setUp = await WhenAUnitIsSetUp(place, file);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(await TheHighestPlaceTheConnectionIsOfferedFor(), Is.EqualTo("every place"),
                "WHAT: the connection is not offered for every level. WHY: a person can only choose what the list of connections offers for the level of the unit. HOW: say that a card repository fills every level.");
            Assert.That(setUp.Check, Is.EqualTo("accepted"),
                "WHAT: the check before saving refuses the unit. WHY: its workflow file and its cards can be read. HOW: check the file the unit names, as for a unit on the lowest level.");
            Assert.That(setUp.Creation, Is.EqualTo("created, asks for freetext"),
                "WHAT: the unit is not created, or its settings have no field for the workflow file. WHY: without the field nobody can see or change which file the unit reads. HOW: accept the connection on every level, and ask for the workflow file there too.");
        }

        [TestCase(2, "epics/missing/workflow.md", "There is no file epics/missing/workflow.md on the default branch of this repository.", TestName = "A unit on the second level is refused when its workflow file is not there")]
        [TestCase(ThirdPlace, BrokenFile, BrokenFile + " cannot be used: state 'planned' has no category.", TestName = "A unit on the third level is refused when its workflow file has a mistake")]
        public async Task A_unit_on_a_level_above_is_refused_when_its_workflow_file_cannot_be_used(int place, string file, string reason)
        {
            repository.Commit(BrokenFile, AWorkflow("IN", "{ id: planned, name: Planned }"));

            var setUp = await WhenAUnitIsSetUp(place, file);

            Assert.That(setUp.Check, Is.EqualTo($"refused: {reason}"),
                "WHAT: the check before saving does not say what is wrong with the workflow file. WHY: the unit would be saved and every refresh of it would fail. HOW: read the file the unit names, and answer with the same reason as on the lowest level.");
        }

        // --- Given ---

        private async Task GivenThreeLevels()
        {
            using (var starting = TheHarness.NewScope())
            {
                DatabaseConfigurator.SeedDatabase(starting.ServiceProvider);
            }

            using var scope = TheHarness.NewScope();
            var added = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(new LevelNames("Program", "Programs", "Initiative", "Initiatives"));
            Assert.That(added, Is.InstanceOf<LevelWriteOutcome.Done>(), $"The third level, which sets the scene, was not added: {added}");
        }

        private async Task GivenTheLowestUnitIsRefreshed()
        {
            await GivenAUnitReading(connection, number: LowestUnit.Number);
            Assert.That(WhenItIsRefreshed(LowestUnit), Is.Null, "The refresh of the lowest level, which sets the scene, failed.");
        }

        private Task GivenTheMiddleUnit() => Seed(context => context.Add(new Portfolio
        {
            Id = MiddleUnit.Number,
            Name = "Product",
            WorkTrackingSystemConnectionId = connection,
            DataRetrievalValue = EpicsFile,
            WorkItemTypes = [],
            ToDoStates = ["Planned"],
            DoingStates = ["Open"],
            DoneStates = ["Closed"],
        }));

        private async Task GivenTheMiddleUnitIsRefreshed()
        {
            await GivenTheMiddleUnit();
            Assert.That(WhenItIsRefreshed(MiddleUnit), Is.Null, "WHAT: the first refresh of the middle level failed. WHY: the scenario goes on from its cards. HOW: read the workflow file the unit names, whatever level the unit is on.");
        }

        // --- When ---

        /// <summary>Refreshes the unit and forecasts its items, as the product does, and answers what went wrong.</summary>
        private string? WhenItIsRefreshed(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            try
            {
                scope.ServiceProvider.GetRequiredService<IUnitRefresh>().TriggerUpdate(unit);
                return null;
            }
#pragma warning disable CA1031 // the scenario observes how a refresh ends, a failure included
            catch (Exception exception)
#pragma warning restore CA1031
            {
                return exception.Message;
            }
        }

        /// <summary>What the form of a new unit does: it checks the settings and then creates the unit.</summary>
        private async Task<SetUpUnit> WhenAUnitIsSetUp(int place, string file)
        {
            using var scope = TheHarness.NewScope();
            var form = ActivatorUtilities.CreateInstance<UpperUnitCollectionEndpoints>(scope.ServiceProvider);
            form.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = Alex, RequestServices = scope.ServiceProvider } };
            var level = LevelId.FromNumber(place);

            var check = (await form.Validate(level, TheSettings(file))).Result;
            var created = (await form.Create(level, TheSettings(file))).Result;

            return new SetUpUnit(WhatTheFormIsTold(check), WhatTheFormIsTold(created), ((created as ObjectResult)?.Value as PortfolioSettingDto)?.Id);
        }

        private static string WhatTheFormIsTold(ActionResult? answer) => (answer as ObjectResult)?.Value switch
        {
            ConnectionValidationResult { IsValid: true } => "accepted",
            ConnectionValidationResult refused => $"refused: {refused.Message}",
            ProblemDetails refused => $"refused: {refused.Detail}",
            PortfolioSettingDto created => $"created, asks for {created.DataRetrievalSchema?.InputKind}",
            var other => $"{other ?? answer}",
        };

        private PortfolioSettingDto TheSettings(string file) => new()
        {
            Name = "Product",
            WorkTrackingSystemConnectionId = connection,
            DataRetrievalValue = file,
            ToDoStates = ["Planned"],
            DoingStates = ["Open", "Running"],
            DoneStates = ["Closed"],
        };

        private async Task<string> TheHighestPlaceTheConnectionIsOfferedFor()
        {
            var answer = await WhenAsked(Alex, "query Offered($id: Int!) { connection(id: $id) { id highestPlace } }", new Dictionary<string, object?> { ["id"] = connection });
            var offered = JsonNode.Parse(answer)?["data"]?["connection"];
            return offered is null ? answer : offered["highestPlace"]?.ToJsonString() ?? "every place";
        }

        // --- Reading ---

        /// <summary>One line per item of the unit: what its card says, what is left below it and whether that is forecast.</summary>
        private async Task<string[]> TheItemsOfTheMiddleUnit()
        {
            using var scope = TheHarness.NewScope();
            var items = ItemsHeldBy(MiddleUnit, scope);
            var forecasts = await scope.ServiceProvider.GetRequiredService<IItemForecastReader>().ForecastsOf([.. items.Select(item => item.Id)], ForecastParts.Completion);

            return [.. items.Select(item =>
            {
                var left = item.FeatureWork.Sum(work => work.RemainingWorkItems);
                var isForecast = left > 0 && forecasts[item.Id].CanBeForecast(item.FeatureWork) && forecasts[item.Id].Completion().GetProbability(85) > 0;
                return $"{AsItsCardSays(item)} | parent {item.ParentReferenceId} | {left} of {item.FeatureWork.Sum(work => work.TotalWorkItems)} cards left | {(isForecast ? "forecast" : "no forecast")}";
            })];
        }

        /// <summary>One line per item of the unit: what its card says, and what the level right below it and the lowest level add up to.</summary>
        private async Task<string[]> TheItemsOfTheTopUnit(UnitId unit)
        {
            using var scope = TheHarness.NewScope();
            var services = scope.ServiceProvider;
            var items = ItemsHeldBy(unit, scope);
            int[] ids = [.. items.Select(item => item.Id)];
            var structure = await services.GetRequiredService<IOrganisationStructureQuery>().Structure(CancellationToken.None);
            var children = await services.GetRequiredService<IFeatureWorkReader>().ChildrenOf(ids, structure);
            var outlooks = await services.GetRequiredService<IUpperItemOutlookReader>().OutlookOfEach(ids);

            return [.. items.Select(item =>
            {
                var below = children[item.Id].Select(child => child.ReferenceId).Order(StringComparer.Ordinal).DefaultIfEmpty("nothing");
                var outlook = outlooks[item.Id];
                return $"{AsItsCardSays(item)} | {string.Join(", ", below)} below, {outlook.ItemsBelowDone} done | {outlook.SizeBelow} cards on the lowest level | {(outlook.Dates is null ? "no forecast" : "forecast")}";
            })];
        }

        private static List<Feature> ItemsHeldBy(UnitId unit, IServiceScope scope)
            => [.. scope.ServiceProvider.GetRequiredService<IFeatureListReader>().FeaturesOfUpperUnit(unit.Number).OrderBy(item => item.ReferenceId, StringComparer.Ordinal)];

        private static string AsItsCardSays(Feature item) => $"{item.ReferenceId} | {item.Name} | {item.State} ({item.StateCategory}) | started {Instant(item.StartedDate)} | closed {Instant(item.ClosedDate)}";

        private static string AWorkflow(string key, params string[] states)
            => $"---\nkey: {key}\nstates:\n{string.Join('\n', states.Select(state => $"  - {state}"))}\nsle: {{ days: 30, probability: 85 }}\n---\n\nOne at a time.\n";

        // --- Every level as the product builds it; the clock and the draws of a forecast are pinned ---

        private static void RegisterEveryLevel(IServiceCollection services, QueueThatRunsAtOnce queue)
        {
            services.AddMvcCore();
            services.AddOptionalFeatureAndTerminologySeeding();
            services.AddOrganisationStructure();
            services.AddWorkItems();
            services.AddForecasting();
            services.AddPromises();
            services.AddLeafCapacity();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, new DateOnly(2026, 10, 2));

            // The installation above brings trackers of its own; here the repository is read.
            services.AddScoped<IWorkTrackingConnectorFactory, WorkTrackingConnectorFactory>();
            services.AddScoped<ITerminologyStore, TerminologyStore>();
            services.AddScoped<OwnerSettingRefusals>();
            services.AddScoped<IRuleEvaluator<Feature>, RuleEvaluator<Feature>>();
            services.AddScoped<IRuleFieldProvider<Feature>, FeatureFieldProvider>();
            services.AddScoped(_ => Mock.Of<IConnectionHealthCheck>());
            services.AddSingleton<IOrphanedFeatureCleanupService, OrphanedFeatureCleanupService>();
            services.AddSingleton<TeamUpdater>();
            services.AddSingleton<UpperUnitUpdater>();
            services.AddSingleton<IUpdateQueueService>(queue);
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
        }

        private sealed record SetUpUnit(string Check, string Creation, int? Number);
    }
}
