using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Claims;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.WorkItemRules;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Application.ConnectionHealth;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Services.Interfaces.Update;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneStructure
{
    /// <summary>
    /// Lighthouse knows an item only because the query of a unit returns it. So it names the parent of an item when a unit
    /// holds that parent, on whatever level, and otherwise shows the bare reference; it never fetches a parent by its key.
    ///
    /// The organisation has four levels: Teams, Initiatives (Checkout, holding Epics), Programs (Roadmap, holding Releases)
    /// and Strategies (Northstar, holding Goals). On each level above the Teams, one item names a parent that is in the
    /// tracker but that no unit's query returns: X-1, X-2 and X-3. The scenarios update the units and read what their lists
    /// answer and what is stored, over a database of their own and with no web host.
    /// </summary>
    [TestFixture]
    public class ParentsComeFromTheItemsOfUnitsTest
    {
        private const string Checkout = "Checkout";

        private const string Roadmap = "Roadmap";

        private const string Northstar = "Northstar";

        private const string Projects = "Projects";

        private const string Blocked = "Blocked";

        private static readonly Dictionary<string, LevelId> LevelOf = new()
        {
            [Checkout] = LevelId.Portfolio,
            [Roadmap] = LevelId.FromNumber(3),
            [Northstar] = LevelId.FromNumber(4),
        };

        private Tracker tracker = null!;

        private List<string> askedOfLinear = null!;

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task GiveTheScenarioItsOrganisation()
        {
            tracker = new Tracker();
            askedOfLinear = [];
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services => Register(services, queue));
            queue.RunIn(harness.NewScope);

            await GivenFourLevelsWithAUnitOnEachUpperOne();
            GivenTheTrackerHolds(
                new TrackedItem("EP-1", "RL-1", FoundBy: Checkout),
                new TrackedItem("EP-2", "G-1", FoundBy: Checkout),
                new TrackedItem("EP-3", "X-1", FoundBy: Checkout),
                new TrackedItem("RL-1", "G-1", FoundBy: Roadmap),
                new TrackedItem("RL-2", "X-2", FoundBy: Roadmap),
                new TrackedItem("G-1", "X-3", FoundBy: Northstar),
                new TrackedItem("X-1", "X-2", FoundBy: null),
                new TrackedItem("X-2", "X-3", FoundBy: null),
                new TrackedItem("X-3", string.Empty, FoundBy: null));
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase(false, TestName = "No_parent_is_asked_for_by_its_key_of_a_tracker_that_is_read_in_full")]
        [TestCase(true, "EP-1", TestName = "Only_the_changed_items_of_a_unit_are_asked_for_by_key_of_a_tracker_that_says_what_changed")]
        public void The_tracker_is_asked_by_key_only_for(bool theTrackerSaysWhatChanged, params string[] expected)
        {
            tracker.SaysWhatChanged = theTrackerSaysWhatChanged;
            GivenTheUnitsWereUpdated();
            GivenTheTrackerNowHolds("EP-1", item => item with { Name = "Pay by invoice", ChangedOnDay = 2 });

            WhenTheUnitsAreUpdated(Checkout, Roadmap, Northstar);

            using (Assert.EnterMultipleScope())
            {
                ThenTheTrackerWasAskedByKeyFor(expected);
                ThenTheItemIsStoredAs("EP-1", "Pay by invoice");
            }
        }

        [TestCase(
            Checkout,
            "EP-1 is under Item RL-1 (https://tracker.example/browse/RL-1)",
            "EP-2 is under Item G-1 (https://tracker.example/browse/G-1)",
            "EP-3 is under X-1")]
        [TestCase(Northstar, "G-1 is under X-3")]
        public async Task A_parent_has_its_name_and_link_only_when_a_unit_holds_it(string unitName, params string[] expected)
        {
            GivenTheUnitsWereUpdated();

            var list = await WhenTheItemsAreListed(unitName);

            ThenTheItemsRead(list, expected);
        }

        [Test]
        public async Task An_item_its_unit_no_longer_finds_is_gone_after_the_update_although_another_item_names_it_as_parent()
        {
            GivenTheUnitsWereUpdated();
            GivenTheTrackerNowHolds("RL-1", item => item with { FoundBy = null });

            WhenTheUnitsAreUpdated(Roadmap);

            var list = await WhenTheItemsAreListed(Checkout);
            using (Assert.EnterMultipleScope())
            {
                ThenTheStoredItemsAre("EP-1", "EP-2", "EP-3", "G-1", "RL-2");
                ThenTheItemsRead(
                    list,
                    "EP-1 is under RL-1",
                    "EP-2 is under Item G-1 (https://tracker.example/browse/G-1)",
                    "EP-3 is under X-1");
            }
        }

        [Test]
        public async Task Items_an_earlier_version_stored_only_as_parents_are_gone_after_a_start()
        {
            GivenStoredItems(new("EP-3", Parent: "X-1", HeldBy: Checkout), new("X-1", Parent: "X-2") { OnceOnlyAParent = true }, new("X-2") { OnceOnlyAParent = true });

            await WhenLighthouseStarts();

            ThenTheStoredItemsAre("EP-3");
        }

        [Test]
        public void A_held_item_that_was_once_stored_only_as_a_parent_opens_a_blocked_period_like_any_other()
        {
            GivenStoredItems(new StoredItem("RL-1", Parent: "G-1", HeldBy: Roadmap) { OnceOnlyAParent = true });
            GivenTheUnitsWereUpdated();
            GivenTheTrackerNowHolds("RL-1", item => item with { State = Blocked });
            GivenTheTrackerNowHolds("RL-2", item => item with { State = Blocked });

            WhenTheUnitsAreUpdated(Roadmap);

            ThenABlockedPeriodIsOpenFor(Roadmap, "RL-1", "RL-2");
        }

        [Test]
        public async Task A_Linear_Project_names_no_parent_and_Linear_is_not_asked_for_Initiatives()
        {
            GivenAUnitThatReadsLinearProjects();

            WhenTheUnitsAreUpdated(Projects);

            var list = await WhenTheItemsAreListed(Projects);
            using (Assert.EnterMultipleScope())
            {
                ThenTheItemsRead(list, "project-1 has no parent");
                ThenLinearWasNeverAskedForInitiatives();
            }
        }

        // --- Given ---

        private async Task GivenFourLevelsWithAUnitOnEachUpperOne()
        {
            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            await GivenALevelWasAddedOnTop(new LevelNames("Program", "Programs", "Release", "Releases"));
            await GivenALevelWasAddedOnTop(new LevelNames("Strategy", "Strategies", "Goal", "Goals"));

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AConnectionTo(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();
            context.Portfolios.AddRange(LevelOf.Select(unit => AUnitOn(unit.Value, unit.Key, connection.Id)));
            await context.SaveChangesAsync();
        }

        private async Task GivenALevelWasAddedOnTop(LevelNames names)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of {names.UnitPlural} must be added on top before the scenario's step; the add answered {outcome}");
        }

        private void GivenAUnitThatReadsLinearProjects()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = AConnectionTo(WorkTrackingSystems.Linear);
            connection.Options.Single(option => option.Key == LinearWorkTrackingOptionNames.ApiKey).Value = "any";
            context.WorkTrackingSystemConnections.Add(connection);
            context.SaveChanges();
            var unit = AUnitOn(LevelId.Portfolio, Projects, connection.Id);
            unit.DoingStates = ["Active"];
            context.Portfolios.Add(unit);
            context.SaveChanges();
        }

        private void GivenTheTrackerHolds(params TrackedItem[] items) => tracker.Items = items.ToDictionary(item => item.Reference);

        private void GivenTheTrackerNowHolds(string reference, Func<TrackedItem, TrackedItem> change) => tracker.Items[reference] = change(tracker.Items[reference]);

        // From the lowest level up, so each unit is updated while the parents above it are not stored yet.
        private void GivenTheUnitsWereUpdated() => WhenTheUnitsAreUpdated(Checkout, Roadmap, Northstar);

        private void GivenStoredItems(params StoredItem[] items)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            foreach (var item in items)
            {
                var stored = new Feature(new TrackedItem(item.Reference, item.Parent, FoundBy: null).AsTheTrackerSendsIt()) { IsParentFeature = item.OnceOnlyAParent };
                stored.UpperUnits.AddRange(context.Portfolios.Where(unit => unit.Name == item.HeldBy));
                context.Features.Add(stored);
            }

            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        // --- When ---

        private void WhenTheUnitsAreUpdated(params string[] unitNames)
        {
            foreach (var unitName in unitNames)
            {
                using var scope = harness.NewScope();
                scope.ServiceProvider.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForPortfolio(NumberOf(scope, unitName)));
            }
        }

        private async Task<FeatureListRead> WhenTheItemsAreListed(string unitName)
        {
            using var scope = harness.NewScope();
            return await scope.ServiceProvider.GetRequiredService<IFeatureListService>().ForUpperUnitAsync(new ClaimsPrincipal(), NumberOf(scope, unitName), CancellationToken.None);
        }

        // The start-up runs this clean-up before Lighthouse answers its first request.
        private async Task WhenLighthouseStarts()
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<IOrphanedFeatureCleanupService>().CleanupAsync();
        }

        // --- Then ---

        private void ThenTheTrackerWasAskedByKeyFor(params string[] expected)
            => Assert.That(
                tracker.AskedForByKey.Distinct(),
                Is.EquivalentTo(expected),
                $"WHAT: the tracker was asked by key for other items than [{string.Join(", ", expected)}]. WHY: an update reads what the query of the unit returns, and by key only those of them that changed; a parent is an item like any other and comes with the query of its own unit. HOW: never ask the tracker for the items that other items name as parent.");

        private void ThenTheItemIsStoredAs(string reference, string name)
        {
            using var scope = harness.NewScope();
            Assert.That(
                scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Where(item => item.ReferenceId == reference).Select(item => item.Name),
                Is.EqualTo([name]),
                $"WHAT: {reference} does not carry the name the tracker gives it now. WHY: an update still brings in what changed on the items of the unit. HOW: keep reading the items the query of the unit returns.");
        }

        private void ThenTheStoredItemsAre(params string[] expected)
        {
            using var scope = harness.NewScope();
            Assert.That(
                scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Select(item => item.ReferenceId),
                Is.EquivalentTo(expected),
                $"WHAT: other items are stored than [{string.Join(", ", expected)}]. WHY: an item is kept only while a unit holds it, whatever names it as parent. HOW: delete every item without a unit after an update and at the start, and store none.");
        }

        private static void ThenTheItemsRead(FeatureListRead list, params string[] expected)
            => Assert.That(
                list.Features.Select(item => $"{item.ReferenceId} {ParentOf(item, list)}"),
                Is.EquivalentTo(expected),
                "WHAT: the list does not show the parents of its items as expected. WHY: a parent that a unit holds, on any level, has its name and link, and any other parent has only the reference the item names. HOW: keep the reference on the item, and take name and link only from the items the units hold.");

        private void ThenABlockedPeriodIsOpenFor(string unitName, params string[] expected)
        {
            using var scope = harness.NewScope();
            var open = scope.ServiceProvider.GetRequiredService<IFeatureBlockedTransitionRepository>().GetOpenSpellsForPortfolio(NumberOf(scope, unitName)).Keys;
            Assert.That(
                scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.Where(item => open.Contains(item.Id)).Select(item => item.ReferenceId),
                Is.EquivalentTo(expected),
                $"WHAT: a blocked period is open for other items of {unitName} than [{string.Join(", ", expected)}]. WHY: an item its unit holds is watched like any other, also when an earlier version stored it only as a parent. HOW: do not leave out an item because it was once a parent only.");
        }

        private void ThenLinearWasNeverAskedForInitiatives()
            => Assert.That(
                askedOfLinear,
                Is.Not.Empty.And.None.Contains("initiative").IgnoreCase,
                "WHAT: Linear was not asked for its Projects at all, or was asked for Initiatives too. WHY: a Project names no parent, so nothing reads an Initiative. HOW: ask Linear for Projects without their Initiatives.");

        private static string ParentOf(Feature item, FeatureListRead list)
        {
            if (item.ParentReferenceId.Length == 0)
            {
                return "has no parent";
            }

            var known = list.Parents.SingleOrDefault(parent => parent.ReferenceId == item.ParentReferenceId);
            return known is null ? $"is under {item.ParentReferenceId}" : $"is under {known.Name} ({known.Url})";
        }

        // --- The installation as the product composes it, with doubles for the trackers and the rights ---

        private void Register(IServiceCollection services, QueueThatRunsAtOnce queue)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
            services.AddWorkItems();
            services.AddForecasting();
            services.AddPromises();
            services.AddLeafCapacity();
            services.AddDefaultSizeGuess();
            services.AddForecastFingerprint();
            UpgradeFixture.RegisterTheForecastingInstallation(services, new DateOnly(2026, 12, 1));
            services.AddScoped<IRuleEvaluator<Feature>, RuleEvaluator<Feature>>();
            services.AddScoped<IRuleFieldProvider<Feature>, FeatureFieldProvider>();
            services.AddSingleton<IUpdateStatusStore>(provider => new InProcessUpdateStatusStore(new ConcurrentDictionary<UpdateKey, UpdateStatus>(), provider.GetRequiredService<ILighthouseClock>()));
            services.AddScoped(_ => Mock.Of<IOAuthCredentialReader>());
            services.AddScoped(_ => Mock.Of<IConnectionHealthCheck>());
            services.AddSingleton<TeamUpdater>();
            services.AddSingleton<UpperUnitUpdater>();
            services.AddScoped<IDomainEventHandler<FeatureBlocked>, FeatureBlockedTransitionCaptureHandler>();

            services.AddScoped<FeatureListActiveWork>();
            services.AddScoped<FeatureListOwners>();
            services.AddScoped<IFeatureListService, FeatureListService>();
            services.AddScoped(_ => TheReaderMayOpenEverything());
            services.AddScoped(_ => NoItemHasAPlace());
            services.AddScoped(_ => EveryMoveIsAllowed());

            services.AddScoped(provider => TheTrackers(provider.GetRequiredService<ICryptoService>()));
        }

        private IWorkTrackingConnectorFactory TheTrackers(ICryptoService crypto)
        {
            var linear = new LinearWorkTrackingConnector(NullLogger<LinearWorkTrackingConnector>.Instance, crypto, StubTransport.RespondingWith((_, asked) =>
            {
                askedOfLinear.Add(asked);
                return LinearWireFormat.ProjectsResponse(LinearWireFormat.AProject("project-1", "Billing", InAnInitiative));
            }));
            var trackers = new Mock<IWorkTrackingConnectorFactory>();
            trackers.Setup(factory => factory.GetWorkTrackingConnector(WorkTrackingSystems.Linear)).Returns(linear);
            trackers.Setup(factory => factory.GetWorkTrackingConnector(WorkTrackingSystems.Jira)).Returns(tracker.Answering());
            return trackers.Object;
        }

        // The Project waits on nothing, and Linear says which Initiative it is in.
        private static string InAnInitiative => $$"""{{LinearWireFormat.BlockedByNothing()}}, "initiatives": {"nodes": [{"id": "initiative-1", "name": "Grow"}]}""";

        private static IRbacAdministrationService TheReaderMayOpenEverything()
        {
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            return rights.Object;
        }

        private static IFeaturePositionMap NoItemHasAPlace()
        {
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
            return positions.Object;
        }

        private static IFeatureMoveAuthorization EveryMoveIsAllowed()
        {
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> asked, ISet<int> _, CancellationToken _) => asked.ToDictionary(item => item.Id, _ => FeatureMoveVerdict.Allowed));
            return moves.Object;
        }

        // --- Fixture builders ---

        private static int NumberOf(IServiceScope scope, string unitName) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios.Single(unit => unit.Name == unitName).Id;

        private static WorkTrackingSystemConnection AConnectionTo(WorkTrackingSystems system)
        {
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(system);
            connection.Name = $"{system}";
            return connection;
        }

        // The query of a unit is its name, so the tracker can say which items it finds.
        private static Portfolio AUnitOn(LevelId level, string name, int connection)
        {
            var unit = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = name,
                WorkItemTypes = ["Item"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress", Blocked],
                DoneStates = ["Done"],
                BlockedRuleSetJson = WorkItemRuleSetJson.Serialize(new WorkItemRuleSet
                {
                    Mode = WorkItemRuleSet.ModeOr,
                    Conditions = [new WorkItemRuleCondition { FieldKey = "feature.state", Operator = RuleOperators.Equals, Value = Blocked }],
                }),
            };
            unit.PlaceOnUpperLevel(level);
            return unit;
        }

        /// <summary>An item as an earlier version left it. That version marked what it stored as a parent, and the mark stays when a unit takes the item.</summary>
        private sealed record StoredItem(string Reference, string Parent = "", string? HeldBy = null)
        {
            public bool OnceOnlyAParent { get; init; }
        }

        /// <summary>An item as the tracker holds it, and the unit whose query finds it, or none.</summary>
        private sealed record TrackedItem(string Reference, string Parent, string? FoundBy)
        {
            public string Name { get; init; } = $"Item {Reference}";

            public string State { get; init; } = "In Progress";

            public int ChangedOnDay { get; init; } = 1;

            public DateTime ChangedAt => new(2026, 11, ChangedOnDay, 8, 0, 0, DateTimeKind.Utc);

            public WorkItemBase AsTheTrackerSendsIt() => new()
            {
                ReferenceId = Reference,
                Name = Name,
                Type = "Item",
                State = State,
                StateCategory = StateCategories.Doing,
                ParentReferenceId = Parent,
                Url = $"https://tracker.example/browse/{Reference}",
                Order = Reference,
                LastChangedRemote = ChangedAt,
            };
        }

        /// <summary>
        /// A tracker that finds the items of a unit's query and also answers any request that names items by their keys. It
        /// notes those keys whatever the request is called, so a new way of asking for a parent is noted as well.
        /// </summary>
        private sealed class Tracker
        {
            public Dictionary<string, TrackedItem> Items { get; set; } = [];

            public bool SaysWhatChanged { get; set; }

            public List<string> AskedForByKey { get; } = [];

            public IWorkTrackingConnector Answering()
            {
                var answering = DispatchProxy.Create<ITrackerRequests, AnsweringEveryRequest>();
                ((AnsweringEveryRequest)answering).Answer = Answer;
                return answering;
            }

            private object Answer(MethodInfo request, object?[] arguments)
            {
                if (request.Name == nameof(IIncrementalSource.SupportsIncrementalSync))
                {
                    return SaysWhatChanged;
                }

                if (arguments.OfType<PortfolioOnItsConnection>().SingleOrDefault() is not { } unit)
                {
                    return request.ReturnType == typeof(bool) ? false : throw NotPartOfAnUpdate(request);
                }

                var found = arguments.OfType<IEnumerable<string>>().SingleOrDefault() is { } keys
                    ? FoundByKey([.. keys])
                    : [.. Items.Values.Where(item => item.FoundBy == unit.Portfolio.DataRetrievalValue)];

                if (request.ReturnType == typeof(Task<List<Feature>>))
                {
                    return Task.FromResult(found.ConvertAll(item => new Feature(item.AsTheTrackerSendsIt())));
                }

                return request.ReturnType == typeof(Task<IReadOnlyList<RemoteRecordStamp>>)
                    ? Task.FromResult<IReadOnlyList<RemoteRecordStamp>>(found.ConvertAll(item => new RemoteRecordStamp(item.Reference, item.ChangedAt)))
                    : throw NotPartOfAnUpdate(request);
            }

            private List<TrackedItem> FoundByKey(IReadOnlyCollection<string> keys)
            {
                AskedForByKey.AddRange(keys);
                return [.. keys.Where(Items.ContainsKey).Select(key => Items[key])];
            }

            private static NotSupportedException NotPartOfAnUpdate(MethodInfo request) => new($"The update of an upper unit asked the tracker for {request.Name}, which this scenario has no answer for.");
        }

        internal interface ITrackerRequests : IWorkTrackingConnector, IFeatureSource, IIncrementalSource;

        internal class AnsweringEveryRequest : DispatchProxy
        {
            public Func<MethodInfo, object?[], object> Answer { get; set; } = null!;

            protected override object Invoke(MethodInfo? targetMethod, object?[]? args) => Answer(targetMethod!, args ?? []);
        }
    }
}
