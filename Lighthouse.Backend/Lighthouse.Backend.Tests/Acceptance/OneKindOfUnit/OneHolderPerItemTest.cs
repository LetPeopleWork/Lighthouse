using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Claims;
using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Factories;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.Promises;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Persistence;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.Architecture;
using Lighthouse.Backend.Tests.StoredData;
using Lighthouse.Backend.Tests.TestDoubles;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.OneKindOfUnit
{
    /// <summary>
    /// An item above the leaf units is held by one upper unit. When the queries of two upper units return the same item,
    /// the first to refresh while it has no holder takes it, keeps it as long as its own query returns it, and is the only
    /// one whose refresh writes it. The other upper unit leaves it out of its list and names the holder instead, or says
    /// only that it is held elsewhere when the reader may not read the holder. An item that leaves its holder leaves that
    /// unit's active Deliveries and stays in its archived ones. The upgrade gives every item to the lowest upper-unit
    /// number that claims it, takes it out of the losers' active Deliveries, and tells System Admins which items moved.
    /// A leaf unit keeps every item its query returns, and a leaf refresh warns once with how many of them another leaf
    /// unit also reads.
    ///
    /// Everything is asked of the services as the product builds them, over a database of the scenario's own, with no
    /// web host. Units read a CSV upload, so what each query returns, and the name it gives an item, is set per unit.
    /// </summary>
    [TestFixture]
    public class OneHolderPerItemTest
    {
        private const string Payments = "Payments";

        private const string Growth = "Growth";

        private ServicePortHarness harness = null!;

        private ItemHolderWorld world = null!;

        [SetUp]
        public void GiveTheScenarioItsOwnDatabase()
        {
            world = new ItemHolderWorld();
            harness = new ServicePortHarness(world.Register);
            world.UseScopesOf(harness.NewScope);
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [TestCase(Payments, Growth)]
        [TestCase(Growth, Payments)]
        public async Task An_item_two_upper_units_read_is_held_by_the_first_to_refresh_and_the_other_names_that_holder(string first, string second)
        {
            var units = world.GivenUpperUnits(
                (Payments, [new QueriedItem("CHK-1", "Checkout as Payments reads it")]),
                (Growth, [new QueriedItem("CHK-1", "Checkout as Growth reads it")]));
            await world.GivenTheUpperUnitWasRefreshed(units[first]);

            await world.WhenTheUpperUnitIsRefreshed(units[second]);

            using (Assert.EnterMultipleScope())
            {
                await world.ThenTheUpperUnitLists(units[first], $"CHK-1 Checkout as {first} reads it");
                await world.ThenTheUpperUnitLists(units[second]);
                await world.ThenTheUpperUnitShowsHeldElsewhere(units[second], $"CHK-1 held by {first}");
                await world.ThenTheUpperUnitShowsHeldElsewhere(units[first]);
            }
        }

        [Test]
        public async Task An_item_stays_with_its_holder_while_its_query_returns_it_and_goes_to_the_other_upper_unit_once_it_does_not()
        {
            var units = world.GivenUpperUnits(
                (Payments, [new QueriedItem("CHK-1", "Checkout as Payments reads it")]),
                (Growth, [new QueriedItem("CHK-1", "Checkout as Growth reads it")]));
            await world.GivenTheUpperUnitWasRefreshed(units[Payments]);
            await world.GivenTheUpperUnitWasRefreshed(units[Growth]);
            await world.GivenTheUpperUnitWasRefreshed(units[Payments]);
            world.GivenTheQueryOfTheUpperUnitReturns(units[Payments]);
            await world.GivenTheUpperUnitWasRefreshed(units[Payments]);

            await world.WhenTheUpperUnitIsRefreshed(units[Growth]);

            using (Assert.EnterMultipleScope())
            {
                await world.ThenTheUpperUnitLists(units[Growth], "CHK-1 Checkout as Growth reads it");
                await world.ThenTheUpperUnitLists(units[Payments]);
                await world.ThenTheUpperUnitShowsHeldElsewhere(units[Growth]);
            }
        }

        [Test]
        public async Task An_item_whose_holder_is_deleted_goes_to_the_other_upper_unit_at_its_next_refresh()
        {
            var units = world.GivenUpperUnits(
                (Payments, [new QueriedItem("CHK-1", "Checkout as Payments reads it")]),
                (Growth, [new QueriedItem("CHK-1", "Checkout as Growth reads it")]));
            await world.GivenTheUpperUnitWasRefreshed(units[Payments]);
            await world.GivenTheUpperUnitWasRefreshed(units[Growth]);
            await world.GivenTheUpperUnitWasDeleted(units[Payments]);

            await world.WhenTheUpperUnitIsRefreshed(units[Growth]);

            using (Assert.EnterMultipleScope())
            {
                await world.ThenTheUpperUnitLists(units[Growth], "CHK-1 Checkout as Growth reads it");
                await world.ThenTheUpperUnitShowsHeldElsewhere(units[Growth]);
            }
        }

        [Test]
        public async Task A_reader_who_may_not_read_the_holder_sees_the_item_held_elsewhere_without_the_holders_name()
        {
            var units = world.GivenUpperUnits(
                (Payments, [new QueriedItem("CHK-1", "Checkout as Payments reads it")]),
                (Growth, [new QueriedItem("CHK-1", "Checkout as Growth reads it"), new QueriedItem("CHK-2", "Dark mode")]));
            await world.GivenTheUpperUnitWasRefreshed(units[Payments]);
            await world.GivenTheUpperUnitWasRefreshed(units[Growth]);
            world.GivenTheReaderMayNotRead(units[Payments]);

            var read = await world.WhenTheReaderAsksForTheListOf(units[Growth]);

            using (Assert.EnterMultipleScope())
            {
                ItemHolderWorld.ThenTheListShows(read, "CHK-2 Dark mode");
                ItemHolderWorld.ThenTheListShowsHeldElsewhere(read, "CHK-1 held by (no access)");
                ItemHolderWorld.ThenTheListNeverNames(read, Payments);
            }
        }

        [Test]
        public async Task An_item_that_leaves_its_holder_leaves_that_units_active_Deliveries_and_stays_in_its_archived_ones()
        {
            var units = world.GivenUpperUnits(
                (Payments, [new QueriedItem("CHK-1", "Checkout"), new QueriedItem("CHK-2", "Dark mode")]),
                (Growth, [new QueriedItem("CHK-3", "Search")]));
            await world.GivenTheUpperUnitWasRefreshed(units[Payments]);
            await world.GivenTheUpperUnitWasRefreshed(units[Growth]);
            var spring = world.GivenADelivery(units[Payments], "Spring release", archived: false, "CHK-1", "CHK-2");
            var winter = world.GivenADelivery(units[Payments], "Winter release", archived: true, "CHK-1", "CHK-2");
            var search = world.GivenADelivery(units[Growth], "Search launch", archived: false, "CHK-1", "CHK-3");
            world.GivenTheQueryOfTheUpperUnitReturns(units[Payments], new QueriedItem("CHK-2", "Dark mode"));

            await world.WhenTheUpperUnitIsRefreshed(units[Payments]);

            using (Assert.EnterMultipleScope())
            {
                world.ThenTheDeliveryHolds(spring, "CHK-2");
                world.ThenTheDeliveryHolds(winter, "CHK-1", "CHK-2");
                world.ThenTheDeliveryHolds(search, "CHK-1", "CHK-3");
            }
        }

        [Test]
        public async Task An_item_read_by_two_leaf_units_counts_for_both_and_each_refresh_warns_once_with_the_count()
        {
            var shared = Enumerable.Range(1, 12).Select(number => $"SH-{number:00}").ToArray();
            var blue = world.GivenALeafUnitReading("Blue", [.. shared, "BL-1", "BL-2"]);
            var green = world.GivenALeafUnitReading("Green", [.. shared, "GR-1"]);
            await world.GivenTheLeafUnitWasRefreshed(green);

            await world.WhenTheLeafUnitIsRefreshed(blue);

            using (Assert.EnterMultipleScope())
            {
                world.ThenTheLeafUnitHolds(blue, 14);
                world.ThenTheLeafUnitHolds(green, 13);
                world.ThenTheRefreshWarnedOnceThatItemsAreSharedNaming("Blue", 12);
            }
        }

        [Test]
        public async Task A_leaf_unit_whose_items_no_other_leaf_unit_reads_refreshes_without_a_sharing_warning()
        {
            var blue = world.GivenALeafUnitReading("Blue", ["BL-1", "BL-2", "BL-3"]);
            var green = world.GivenALeafUnitReading("Green", ["GR-1"]);
            await world.GivenTheLeafUnitWasRefreshed(green);

            await world.WhenTheLeafUnitIsRefreshed(blue);

            using (Assert.EnterMultipleScope())
            {
                world.ThenTheLeafUnitHolds(blue, 3);
                world.ThenTheRefreshDidNotWarnThatItemsAreShared();
            }
        }

        /// <summary>
        /// At most one holder per item; the holder's query returns it; the holder keeps it while its query returns
        /// it; only the holder's refresh writes it. Sequences of refreshes, query changes and deletions over two or three
        /// upper units whose queries return subsets of one to four items, compared after every refresh and deletion with
        /// a dictionary model of claims and holders. Each query gives an item a name of its own, so a write by a unit
        /// that does not hold the item shows. There is no shrinking: a failure prints its seed and the steps so far, and
        /// the seed replays it.
        /// </summary>
        [TestCase(4)]
        [TestCase(6)]
        [TestCase(10)]
        [TestCase(12)]
        public async Task Over_any_order_of_refreshes_and_deletions_each_item_has_one_holder_that_keeps_it_while_its_query_returns_it(int seed)
        {
            var steps = HolderSteps.Generated(seed);
            var model = new HolderModel(steps.UpperUnitNames);
            var units = world.GivenUpperUnits([.. steps.UpperUnitNames.Select(name => (name, model.QueryOf(name)))]);

            foreach (var step in steps.All)
            {
                await world.WhenTheStepIsTaken(step, units);
                model.Take(step);

                if (step.Kind != HolderStepKind.QueryChanges)
                {
                    await world.ThenEveryUpperUnitShowsWhatTheModelHolds(model, units, $"seed {seed}, after {steps.Trace(step)}");
                }
            }

            Assert.That(model.CasesReached, Is.EquivalentTo(HolderModel.EveryCase),
                $"Seed {seed} reached only [{string.Join(", ", model.CasesReached)}] of the cases the property must cover. "
                + "A seed that never makes two units return one item, deletes a holder or drops an item from the holder's query proves nothing about that case; pick a seed that reaches all three.");
        }

        /// <summary>
        /// The upgrade on SQLite. Upper units 4 (Payments) and 9 (Growth) both claim CHK-1 and CHK-3, and only 9 claims
        /// CHK-2. Growth's active Spring release holds CHK-1 and CHK-2, its archived Winter release holds CHK-1, and
        /// Payments' active launch holds CHK-1.
        /// </summary>
        [Test]
        public async Task After_the_upgrade_an_item_two_upper_units_read_belongs_to_the_lower_number_and_leaves_the_others_active_Delivery()
        {
            var databaseFile = Path.Combine(Path.GetTempPath(), $"item-holder-upgrade-{Guid.NewGuid():N}.db");
            await using var upgrade = ItemHolderUpgradeScenario.OnSqlite(databaseFile, "20261212105211_MoveUnitsIntoOneTable");
            try
            {
                await upgrade.GivenThePreviousReleaseStoredTwoUpperUnitsClaimingTheSameItems();

                await upgrade.WhenThisReleaseStartsOnTheDatabase();

                await upgrade.ThenEachItemBelongsToTheLowerNumberAndTheNotesSayWhatMoved();
            }
            finally
            {
                await upgrade.DisposeAsync();
                SqliteFiles.Delete(databaseFile);
            }
        }
    }

    /// <summary>The upgrade over two claims, shared by the SQLite scenario and its Postgres twin.</summary>
    internal sealed class ItemHolderUpgradeScenario : IAsyncDisposable
    {
        private const int Payments = 4;

        private const int Growth = 9;

        private static readonly DateTime Recorded = new(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc);

        private readonly ServiceProvider services;

        private readonly StoredSchema schema;

        private readonly ItemHolderWorld world;

        private readonly string lastMigrationOfThePreviousRelease;

        private readonly Dictionary<string, int> deliveries = [];

        private bool disposed;

        private ItemHolderUpgradeScenario(Action<DbContextOptionsBuilder> useTheDatabase, string lastMigrationOfThePreviousRelease)
        {
            this.lastMigrationOfThePreviousRelease = lastMigrationOfThePreviousRelease;
            world = new ItemHolderWorld();
            var collection = new ServiceCollection();
            collection.AddLogging();
            collection.AddSingleton<ICryptoService, FakeCryptoService>();
            collection.AddSingleton<ILighthouseClock>(new FakeLighthouseClock(TestToday.FrozenNow));
            collection.AddDbContext<LighthouseAppContext>(options =>
            {
                useTheDatabase(options);
                options.AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance, UnitsReadKnowTheirConnection.Instance);
            });
            Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddScoped<Lighthouse.Backend.Modules.OrganisationSetup.Contracts.IOrganisationStructureQuery, Lighthouse.Backend.Tests.TestDoubles.StructureNotBuilt>(collection);
            collection.AddScoped<IUnitReader, UnitReader>();
            collection.AddScoped<IRepository<WorkTrackingSystemConnection>, WorkTrackingSystemConnectionRepository>();
            collection.AddScoped<IConnectionReader, ConnectionReader>();
            world.Register(collection);
            services = collection.BuildServiceProvider();
            world.UseScopesOf(services.CreateScope);
            schema = new StoredSchema(services);
        }

        public static ItemHolderUpgradeScenario OnSqlite(string databaseFile, string lastMigrationOfThePreviousRelease)
            => new(options => options.UseSqlite($"Data Source={databaseFile};Pooling=False", DatabaseConfigurator.ConfigureSqlite), lastMigrationOfThePreviousRelease);

        public static ItemHolderUpgradeScenario OnPostgres(string connectionString, string lastMigrationOfThePreviousRelease)
            => new(options => options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Lighthouse.Migrations.Postgres")), lastMigrationOfThePreviousRelease);

        public async ValueTask DisposeAsync()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            await services.DisposeAsync();
        }

        // --- Given ---

        public async Task GivenThePreviousReleaseStoredTwoUpperUnitsClaimingTheSameItems()
        {
            using (var scope = services.CreateScope())
            {
                await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().GetService<IMigrator>().MigrateAsync(lastMigrationOfThePreviousRelease);
            }

            await schema.Insert("WorkTrackingSystemConnections", new() { ["Id"] = 1, ["Name"] = "Jira Cloud", ["WorkTrackingSystem"] = (int)WorkTrackingSystems.Jira, ["AuthenticationMethodKey"] = "jira.cloud", ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("OrganisationStructures", new() { ["Id"] = 1, ["ConcurrencyToken"] = Guid.NewGuid() });
            await schema.Insert("Levels", new() { ["Key"] = 1, ["Ordinal"] = 1, ["OrganisationStructureId"] = 1, ["UnitSingular"] = "Team", ["UnitPlural"] = "Teams", ["ItemSingular"] = "Work Item", ["ItemPlural"] = "Work Items" });
            await schema.Insert("Levels", new() { ["Key"] = 2, ["Ordinal"] = 2, ["OrganisationStructureId"] = 1, ["UnitSingular"] = "Portfolio", ["UnitPlural"] = "Portfolios", ["ItemSingular"] = "Feature", ["ItemPlural"] = "Features" });

            await schema.Insert("Units", AnUpperUnit(Payments, "Payments"));
            await schema.Insert("Units", AnUpperUnit(Growth, "Growth"));

            await schema.Insert("Features", AnItem(1, "CHK-1", "One-click checkout"));
            await schema.Insert("Features", AnItem(2, "CHK-2", "Dark mode"));
            await schema.Insert("Features", AnItem(3, "CHK-3", "Search"));

            // The higher number claims first, so an upgrade that keeps whichever claim was stored first gives the item to it.
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 1, ["PortfoliosId"] = Growth });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 1, ["PortfoliosId"] = Payments });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 2, ["PortfoliosId"] = Growth });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 3, ["PortfoliosId"] = Growth });
            await schema.Insert("FeaturePortfolio", new() { ["FeaturesId"] = 3, ["PortfoliosId"] = Payments });

            await GivenADelivery(1, "Spring release", Growth, archived: false, 1, 2);
            await GivenADelivery(2, "Winter release", Growth, archived: true, 1);
            await GivenADelivery(3, "Payments launch", Payments, archived: false, 1);

            await schema.SetSequencesToTheHighestNumberStored();
        }

        // --- When ---

        public Task WhenThisReleaseStartsOnTheDatabase()
        {
            using var scope = services.CreateScope();
            DatabaseConfigurator.ApplyMigrations(scope.ServiceProvider);
            return Task.CompletedTask;
        }

        // --- Then ---

        public async Task ThenEachItemBelongsToTheLowerNumberAndTheNotesSayWhatMoved()
        {
            using (Assert.EnterMultipleScope())
            {
                await world.ThenTheUpperUnitLists(Payments, "CHK-1 One-click checkout", "CHK-3 Search");
                await world.ThenTheUpperUnitLists(Growth, "CHK-2 Dark mode");
                await world.ThenTheUpperUnitShowsHeldElsewhere(Growth, "CHK-1 held by Payments", "CHK-3 held by Payments");
                world.ThenTheDeliveryHolds(deliveries["Spring release"], "CHK-2");
                world.ThenTheDeliveryHolds(deliveries["Winter release"], "CHK-1");
                world.ThenTheDeliveryHolds(deliveries["Payments launch"], "CHK-1");
                await world.ThenTheUpgradeNotesSayWhatMoved(
                    "CHK-1 One-click checkout: lost by Growth, held by Payments, left Spring release",
                    "CHK-3 Search: lost by Growth, held by Payments, left no Delivery");
            }
        }

        private async Task GivenADelivery(int id, string name, int upperUnit, bool archived, params int[] items)
        {
            var row = new Dictionary<string, object?> { ["Id"] = id, ["Name"] = name, ["Date"] = Recorded.AddDays(90), ["PortfolioId"] = upperUnit, ["ConcurrencyToken"] = Guid.NewGuid() };
            if (archived)
            {
                row["ArchivedOn"] = Recorded;
            }

            await schema.Insert("Deliveries", row);
            foreach (var item in items)
            {
                await schema.Insert("DeliveryFeature", new() { ["DeliveryId"] = id, ["FeaturesId"] = item });
            }

            deliveries[name] = id;
        }

        private static Dictionary<string, object?> AnUpperUnit(int number, string name) => new()
        {
            ["LevelId"] = 2,
            ["Id"] = number,
            ["Kind"] = "Portfolio",
            ["Name"] = name,
            ["DataRetrievalValue"] = $"project = {name.ToUpperInvariant()}",
            ["WorkTrackingSystemConnectionId"] = 1,
            ["ConcurrencyToken"] = Guid.NewGuid(),
            ["UpdateTime"] = Recorded,
        };

        private static Dictionary<string, object?> AnItem(int id, string referenceId, string name) => new()
        {
            ["Id"] = id, ["Name"] = name, ["ReferenceId"] = referenceId, ["ParentReferenceId"] = "", ["OwningTeam"] = "", ["Type"] = "Epic", ["State"] = "In Progress", ["Order"] = "a", ["Tags"] = "[]", ["AdditionalFieldValues"] = "{}", ["EstimatedSize"] = 0,
        };
    }

    /// <summary>
    /// The scenario context: the services as the product builds them, what each unit's query returns, who the reader may
    /// read, and the warnings logged. The steps of every scenario go through it.
    /// </summary>
    internal sealed class ItemHolderWorld
    {
        private const string ItemLeftUpperUnit = "Lighthouse.Backend.Modules.WorkItems.Contracts.ItemLeftUpperUnit";

        private const string UpperUploadHeader = "ID,Name,State,Type,Started Date,Closed Date,Created Date,Parent Reference Id,Tags,Owning Team,Estimated Size";

        private const string LeafUploadHeader = "ID,Name,State,Type,Started Date,Closed Date,Created Date,Parent Reference Id,Tags";

        private const string SharingWarning = "also read by another";

        private static readonly Lazy<StartUpReactions> Reactions = new(StartUpReactions.Read);

        private static readonly ClaimsPrincipal Reader = new();

        private readonly HashSet<int> upperUnitsTheReaderMayNotRead = [];

        private readonly WarningsLogged warnings = new();

        private readonly QueueThatRunsAtOnce queue = new();

        private Func<IServiceScope> newScope = null!;

        private int? connectionId;

        public void UseScopesOf(Func<IServiceScope> scopes)
        {
            newScope = scopes;
            queue.RunIn(scopes);
        }

        // --- Given ---

        public Dictionary<string, int> GivenUpperUnits(params (string Name, QueriedItem[] Items)[] units)
        {
            using var scope = newScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = TheCsvConnection(dbContext);
            var created = units.Select(unit => (unit.Name, Stored: new Portfolio
            {
                Name = unit.Name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = UpperUpload(unit.Items),
                WorkItemTypes = ["Feature"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            })).ToList();
            dbContext.Portfolios.AddRange(created.Select(unit => unit.Stored));
            dbContext.SaveChanges();

            return created.ToDictionary(unit => unit.Name, unit => unit.Stored.Id, StringComparer.Ordinal);
        }

        public void GivenTheQueryOfTheUpperUnitReturns(int upperUnit, params QueriedItem[] items)
        {
            using var scope = newScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            dbContext.Portfolios.Single(unit => unit.Id == upperUnit).DataRetrievalValue = UpperUpload(items);
            dbContext.SaveChanges();
        }

        public Task GivenTheUpperUnitWasRefreshed(int upperUnit) => WhenTheUpperUnitIsRefreshed(upperUnit);

        public async Task GivenTheUpperUnitWasDeleted(int upperUnit)
        {
            using var scope = newScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().Delete(UnitId.ForPortfolio(upperUnit), CancellationToken.None);
            Assert.That(outcome, Is.InstanceOf<DeletionOutcome.Deleted>(),
                $"Deleting upper unit {upperUnit} answered {outcome}, not that it was deleted. The scenario needs the holder gone; find why the deletion was refused.");
        }

        public void GivenTheReaderMayNotRead(int upperUnit) => upperUnitsTheReaderMayNotRead.Add(upperUnit);

        public int GivenADelivery(int upperUnit, string name, bool archived, params string[] items)
        {
            using var scope = newScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var itemIds = dbContext.Features.Where(item => items.Contains(item.ReferenceId)).Select(item => item.Id).ToList();
            var delivery = new Delivery(name, new DateTime(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc), upperUnit);
            delivery.ReplaceFeatures(itemIds);
            if (archived)
            {
                delivery.Archive(new DateTime(2026, 11, 30, 0, 0, 0, DateTimeKind.Utc));
            }

            dbContext.Deliveries.Add(delivery);
            dbContext.SaveChanges();
            return delivery.Id;
        }

        public int GivenALeafUnitReading(string name, string[] items)
        {
            using var scope = newScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var leaf = new Team
            {
                Name = name,
                WorkTrackingSystemConnectionId = TheCsvConnection(dbContext),
                DataRetrievalValue = string.Join('\n', [LeafUploadHeader, .. items.Select(item => $"{item},Story {item},In Progress,User Story,2026-10-05,,2026-10-02,,")]),
                WorkItemTypes = ["User Story"],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
                ThroughputHistory = 30,
            };
            dbContext.Teams.Add(leaf);
            dbContext.SaveChanges();
            return leaf.Id;
        }

        public Task GivenTheLeafUnitWasRefreshed(int leafUnit) => WhenTheLeafUnitIsRefreshed(leafUnit);

        // --- When ---

        public async Task WhenTheUpperUnitIsRefreshed(int upperUnit)
        {
            using var scope = newScope();
            var upperUnits = scope.ServiceProvider.GetRequiredService<IRepository<Portfolio>>();
            var stored = upperUnits.GetById(upperUnit)!;
            await scope.ServiceProvider.GetRequiredService<IUpperUnitRefresh>().UpdateFeaturesForPortfolio(stored.OnItsConnection());
            await upperUnits.Save();
        }

        public async Task WhenTheLeafUnitIsRefreshed(int leafUnit)
        {
            warnings.StartAfresh();
            using var scope = newScope();
            var stored = scope.ServiceProvider.GetRequiredService<IRepository<Team>>().GetById(leafUnit)!;
            await scope.ServiceProvider.GetRequiredService<ITeamDataService>().UpdateTeamData(stored.OnItsConnection());
        }

        public Task<ListRead> WhenTheReaderAsksForTheListOf(int upperUnit) => ListOf(upperUnit);

        public async Task WhenTheStepIsTaken(HolderStep step, IReadOnlyDictionary<string, int> units)
        {
            switch (step.Kind)
            {
                case HolderStepKind.QueryChanges:
                    GivenTheQueryOfTheUpperUnitReturns(units[step.UpperUnit], [.. step.Items]);
                    break;
                case HolderStepKind.Refresh:
                    await WhenTheUpperUnitIsRefreshed(units[step.UpperUnit]);
                    break;
                case HolderStepKind.Deletion:
                    await GivenTheUpperUnitWasDeleted(units[step.UpperUnit]);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step), step.Kind, "A step the generator does not make.");
            }
        }

        // --- Then ---

        public async Task ThenTheUpperUnitLists(int upperUnit, params string[] expected)
            => ThenTheListShows(await ListOf(upperUnit), expected);

        public async Task ThenTheUpperUnitShowsHeldElsewhere(int upperUnit, params string[] expected)
            => ThenTheListShowsHeldElsewhere(await ListOf(upperUnit), expected);

        public static void ThenTheListShows(ListRead read, params string[] expected)
            => Assert.That(read.Rows, Is.EqualTo(expected.Order(StringComparer.Ordinal).ToList()),
                $"The Features of upper unit {read.UpperUnit} read [{string.Join("; ", read.Rows)}], not [{string.Join("; ", expected)}]. "
                + "An item belongs to one upper unit: the one that took it first while nobody held it and whose query still returns it. "
                + "Listing it in the other unit too, or under the name another unit's query gives it, means a unit that does not hold the item reads or wrote it. "
                + "Read the unit's items through its holder, and let only the holder's refresh write them.");

        public static void ThenTheListShowsHeldElsewhere(ListRead read, params string[] expected)
        {
            if (read.HeldElsewhere is null)
            {
                Assert.Fail($"The feature-list answer of upper unit {read.UpperUnit} has no HeldElsewhere list. "
                    + "The other upper unit must name who holds an item its query returns, so the answer carries HeldElsewhere: each item's reference id and the holder's name, "
                    + "or no name when the reader may not read the holder. Add it to the feature-list read.");
                return;
            }

            Assert.That(read.HeldElsewhere, Is.EqualTo(expected.ToList()),
                $"Upper unit {read.UpperUnit} names as held elsewhere [{string.Join("; ", read.HeldElsewhere)}], not [{string.Join("; ", expected)}]. "
                + "These are the items its query returns that another unit holds, by reference id, each with the holder's name, or (no access) when the reader may not read the holder. "
                + "Its own items, and items nobody holds, are not among them.");
        }

        public static void ThenTheListNeverNames(ListRead read, string upperUnitName)
            => Assert.That(read.HeldElsewhere ?? [], Has.None.Contains(upperUnitName),
                $"The list names {upperUnitName}, which the reader may not read. A unit the reader may not see is never named; say only that the item is held elsewhere.");

        public void ThenTheDeliveryHolds(int delivery, params string[] expected)
        {
            using var scope = newScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var name = dbContext.Deliveries.Where(each => each.Id == delivery).Select(each => each.Name).Single();
            var held = (from link in dbContext.Set<DeliveryFeature>()
                        join item in dbContext.Features on link.FeatureId equals item.Id
                        where link.DeliveryId == delivery
                        select item.ReferenceId).AsEnumerable().Order(StringComparer.Ordinal).ToList();

            Assert.That(held, Is.EqualTo(expected.ToList()),
                $"Delivery {name} holds [{string.Join(", ", held)}], not [{string.Join(", ", expected)}]. "
                + "An item that leaves an upper unit leaves that unit's active Deliveries, and its archived Deliveries keep it as they were when archived; "
                + "Deliveries of other units are untouched. Remove the item only from the losing unit's active Deliveries.");
        }

        public void ThenTheLeafUnitHolds(int leafUnit, int expected)
        {
            using var scope = newScope();
            var held = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkItems.Count(item => item.TeamId == leafUnit);
            Assert.That(held, Is.EqualTo(expected),
                $"Leaf unit {leafUnit} holds {held} Work Items, not {expected}. A Work Item two leaf units read counts for both; neither may lose it to the other.");
        }

        public void ThenTheRefreshWarnedOnceThatItemsAreSharedNaming(string leafUnitName, int count)
        {
            var sharing = warnings.Containing(SharingWarning);
            var why = $"The refresh of {leafUnitName} logged these warnings about shared Work Items: [{string.Join("; ", sharing)}]. "
                + $"It must log exactly one, naming the leaf unit and the {count} of its Work Items another leaf unit also reads, never one per Work Item.";
            Assert.That(sharing, Has.Count.EqualTo(1), why);
            Assert.That(sharing.Count > 0 ? sharing[0] : string.Empty, Does.Contain($"{count} Work Items of").And.Contain(leafUnitName), why);
        }

        public void ThenTheRefreshDidNotWarnThatItemsAreShared()
        {
            var sharing = warnings.Containing(SharingWarning);
            Assert.That(sharing, Is.Empty,
                $"The refresh warned [{string.Join("; ", sharing)}] although no other leaf unit reads its Work Items. Warn only when the count is above zero.");
        }

        public async Task ThenEveryUpperUnitShowsWhatTheModelHolds(HolderModel model, IReadOnlyDictionary<string, int> units, string when)
        {
            foreach (var name in model.LiveUpperUnits)
            {
                var read = await ListOf(units[name]);
                var expectedRows = model.HeldBy(name);
                var expectedElsewhere = model.HeldElsewhereFor(name);
                using var _ = Assert.EnterMultipleScope();
                Assert.That(read.Rows, Is.EqualTo(expectedRows),
                    $"With {when}, upper unit {name} lists [{string.Join("; ", read.Rows)}], but it holds [{string.Join("; ", expectedRows)}]. "
                    + "Each item has at most one holder; it is the unit that took it first while nobody held it, it keeps the item while its own query returns it, "
                    + "and only its refresh writes the item. Replay the seed to see the steps.");
                Assert.That(read.HeldElsewhere, Is.EqualTo(expectedElsewhere),
                    $"With {when}, upper unit {name} names as held elsewhere [{string.Join("; ", read.HeldElsewhere ?? ["(no HeldElsewhere list in the answer)"])}], "
                    + $"but [{string.Join("; ", expectedElsewhere)}] are claimed by it and held by another unit. Replay the seed to see the steps.");
            }
        }

        public async Task ThenTheUpgradeNotesSayWhatMoved(params string[] expected)
        {
            using var scope = newScope();
            var notes = await scope.ServiceProvider.GetRequiredService<IOrganisationStructureQuery>().UpgradeNotes(CancellationToken.None);
            var moved = notes.GetType().GetProperty("MovedItems")?.GetValue(notes) as IEnumerable;
            if (moved is null)
            {
                Assert.Fail("The upgrade notes carry no MovedItems list. After the upgrade a System Admin must see which items moved to another upper unit; "
                    + "add MovedItems to the upgrade notes, one line per moved item and losing unit.");
                return;
            }

            var lines = moved.Cast<object>().Select(line =>
            {
                var left = ((IEnumerable)Member(line, "LeftDeliveries")!).Cast<string>().ToList();
                return $"{Member(line, "ReferenceId")} {Member(line, "ItemName")}: lost by {Member(line, "LostByName")}, held by {Member(line, "HolderName")}, "
                    + $"left {(left.Count == 0 ? "no Delivery" : string.Join(", ", left))}";
            }).ToList();

            Assert.That(lines, Is.EqualTo(expected.ToList()),
                $"The upgrade notes say these items moved: [{string.Join("; ", lines)}], not [{string.Join("; ", expected)}]. "
                + "Each item the upgrade gave to the lowest upper-unit number is one line per unit that lost it, with its name, the loser, the holder "
                + "and the active Deliveries of the loser it left, ordered by reference id.");
        }

        // --- What the scenario reads ---

        private async Task<ListRead> ListOf(int upperUnit)
        {
            using var scope = newScope();
            var read = await scope.ServiceProvider.GetRequiredService<IFeatureListService>().ForUpperUnitAsync(Reader, upperUnit, CancellationToken.None);
            var rows = read.Features.Select(item => $"{item.ReferenceId} {item.Name}").Order(StringComparer.Ordinal).ToList();
            var heldElsewhere = read.GetType().GetProperty("HeldElsewhere")?.GetValue(read) is IEnumerable lines
                ? lines.Cast<object>().Select(line => $"{Member(line, "ReferenceId")} held by {Member(line, "HolderName") ?? "(no access)"}").ToList()
                : null;

            return new ListRead(upperUnit, rows, heldElsewhere);
        }

        private static object? Member(object line, string name) => line.GetType().GetProperty(name)?.GetValue(line);

        private int TheCsvConnection(LighthouseAppContext dbContext)
        {
            if (connectionId is { } known)
            {
                return known;
            }

            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance).CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Csv);
            connection.Name = "Upload";
            connection.Options.Single(option => option.Key == CsvWorkTrackingOptionNames.DateTimeFormat).Value = "yyyy-MM-dd";
            dbContext.WorkTrackingSystemConnections.Add(connection);
            dbContext.SaveChanges();
            connectionId = connection.Id;
            return connection.Id;
        }

        private static string UpperUpload(IEnumerable<QueriedItem> items)
            => string.Join('\n', [UpperUploadHeader, .. items.Select(item => $"{item.ReferenceId},{item.Name},In Progress,Feature,2026-10-01,,2026-09-20,,,,3")]);

        // --- The services as the product builds them ---

        public void Register(IServiceCollection services)
        {
            UnitServicesAsTheProductBuildsThem.Register(services, Reactions.Value.ToADeletedUnit, queue, new UnitEventsSeen(), new ForecastsAskedFor());

            services.AddSingleton<ILoggerProvider>(warnings);
            services.AddDefaultSizeGuess();
            services.AddScoped(_ => PortDoubles.PremiumLicence());
            services.AddScoped(_ => RefreshSettingsAsSeeded());
            services.AddSingleton<Cache<string, object>>();
            services.AddSingleton<UpdateCancellationContext>();
            services.AddSingleton<IDomainEventDispatcher, DomainEventDispatcher>();

            services.AddScoped<IRepository<Team>>(provider => provider.GetRequiredService<TeamRepository>());
            services.AddScoped<IUnitStore, UnitStore>();
            services.AddScoped<IPortfolioRepository>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IRepository<Portfolio>>(provider => provider.GetRequiredService<PortfolioRepository>());
            services.AddScoped<IFeatureRepository, FeatureRepository>();
            services.AddScoped<IFeatureListReader>(provider => provider.GetRequiredService<IFeatureRepository>());
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();
            services.AddScoped<IWorkItemStateTransitionRepository, WorkItemStateTransitionRepository>();
            services.AddScoped<IFeatureStateTransitionRepository, FeatureStateTransitionRepository>();
            services.AddScoped<IWorkItemBlockedTransitionRepository, WorkItemBlockedTransitionRepository>();
            services.AddScoped<IFeatureBlockedTransitionRepository, FeatureBlockedTransitionRepository>();
            services.AddScoped<IOptionalFeatureReader, OptionalFeatureReader>();
            services.AddScoped<IOptionalFeatureStore, OptionalFeatureStore>();
            services.AddScoped<IBlackoutPeriodStore, BlackoutPeriodStore>();
            services.AddScoped<IRecurringBlackoutRuleStore, RecurringBlackoutRuleStore>();

            services.AddScoped<IWorkTrackingConnectorFactory, WorkTrackingConnectorFactory>();
            services.AddScoped<CsvWorkTrackingConnector>();

            services.AddScoped<IFeatureOrderingPolicyProvider, FeatureOrderingPolicyProvider>();
            services.AddScoped<IFeatureOrdering, FeatureOrdering>();
            services.AddScoped<IRuleEvaluator<WorkItem>, RuleEvaluator<WorkItem>>();
            services.AddScoped<IRuleFieldProvider<WorkItem>, WorkItemFieldProvider>();
            services.AddScoped<IBlockedItemService, BlockedItemService>();
            services.AddScoped<IDependencyReconciler, DependencyReconciler>();
            services.AddScoped<IDependencyHonourPolicy, DependencyHonourPolicy>();
            services.AddScoped<IDependencyDecision, DependencyDecision>();
            services.AddScoped<IDependencyRefreshReporter, DependencyRefreshReporter>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>();
            services.AddScoped<Lighthouse.Backend.Modules.Forecasting.Contracts.IItemForecastReader>(provider => provider.GetRequiredService<Lighthouse.Backend.Modules.Forecasting.Adapters.Persistence.ItemForecastStore>());

            services.AddScoped<IBlackoutPeriodService, BlackoutPeriodService>();
            services.AddScoped<ForecastFilterRuleService>();
            services.AddScoped<IThroughputFilter>(provider => provider.GetRequiredService<ForecastFilterRuleService>());
            services.AddScoped<ForecastingAnswersToFlowMetrics>();
            services.AddScoped<ITeamForecastWindow>(provider => provider.GetRequiredService<ForecastingAnswersToFlowMetrics>());
            services.AddLeafCapacity();
            services.AddScoped<ITeamMetricsService, TeamMetricsService>();
            services.AddScoped<IUpperUnitMetricsService, UpperUnitMetricsService>();
            services.AddScoped<ItemSizes>();

            services.AddWorkItemRefresh();
            services.AddScoped<ITeamDataService, TeamDataService>();

            services.AddScoped<IFeaturePositionMap, FeaturePositionMap>();
            services.AddScoped<FeatureDependencyRendering>();
            services.AddScoped<FeatureListActiveWork>();
            services.AddScoped<FeatureListOwners>();
            services.AddScoped(_ => EveryMoveAllowed());
            services.AddScoped(_ => TheReadersAccess());
            services.AddScoped<IFeatureListService, FeatureListService>();

            services.AddPromises();
            foreach (var reaction in Reactions.Value.ToAnItemLeavingAnUpperUnit)
            {
                services.Add(reaction);
            }
        }

        /// <summary>The two refresh intervals a newly seeded database holds; the metrics a refresh renews read them.</summary>
        private static IAppSettingService RefreshSettingsAsSeeded()
        {
            var settings = new Mock<IAppSettingService>();
            settings.Setup(service => service.GetTeamDataRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 10 });
            settings.Setup(service => service.GetFeatureRefreshSettings()).Returns(new RefreshSettings { Interval = 60, RefreshAfter = 180, StartDelay = 15 });
            return settings.Object;
        }

        private static IFeatureMoveAuthorization EveryMoveAllowed()
        {
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) =>
                    requested.ToDictionary(item => item.Id, _ => FeatureMoveVerdict.Allowed));
            return moves.Object;
        }

        /// <summary>The reader may read every unit but those the scenario hides from them.</summary>
        private IRbacAdministrationService TheReadersAccess()
        {
            var access = new Mock<IRbacAdministrationService>();
            access.Setup(rbac => rbac.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> requested, CancellationToken _) => (IReadOnlyList<int>)[.. requested.Where(unit => !upperUnitsTheReaderMayNotRead.Contains(unit))]);
            access.Setup(rbac => rbac.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> requested, CancellationToken _) => (IReadOnlyList<int>)[.. requested]);
            return access.Object;
        }

        /// <summary>
        /// The reactions the start-up code registers. The reaction to an item leaving an upper unit is looked up by the
        /// event's full name, so this scenario builds before that event exists and simply has no reaction until it does.
        /// </summary>
        private sealed record StartUpReactions(IReadOnlyList<ServiceDescriptor> ToADeletedUnit, IReadOnlyList<ServiceDescriptor> ToAnItemLeavingAnUpperUnit)
        {
            public static StartUpReactions Read()
                => new(
                    StartUpDomainEventHandlers.RegistrationsOf(typeof(UnitDeleted)),
                    StartUpDomainEventHandlers.EventNamed(ItemLeftUpperUnit) is { } itemLeft ? StartUpDomainEventHandlers.RegistrationsOf(itemLeft) : []);
        }

        /// <summary>Every warning logged since the last refresh began.</summary>
        private sealed class WarningsLogged : ILoggerProvider
        {
            private readonly ConcurrentQueue<string> logged = new();

            public ILogger CreateLogger(string categoryName) => new Writer(logged);

            public void StartAfresh() => logged.Clear();

            public IReadOnlyList<string> Containing(string fragment) => [.. logged.Where(message => message.Contains(fragment, StringComparison.Ordinal))];

            public void Dispose()
            {
                // Nothing is held open.
            }

            private sealed class Writer(ConcurrentQueue<string> logged) : ILogger
            {
                public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

                public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

                public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                {
                    if (logLevel == LogLevel.Warning)
                    {
                        logged.Enqueue(formatter(state, exception));
                    }
                }
            }
        }
    }

    internal sealed record QueriedItem(string ReferenceId, string Name);

    internal sealed record ListRead(int UpperUnit, IReadOnlyList<string> Rows, IReadOnlyList<string>? HeldElsewhere);

    internal enum HolderStepKind
    {
        Refresh,
        QueryChanges,
        Deletion,
    }

    internal sealed record HolderStep(int Number, HolderStepKind Kind, string UpperUnit, IReadOnlyList<QueriedItem> Items)
    {
        public override string ToString() => Kind switch
        {
            HolderStepKind.Refresh => $"{Number}: {UpperUnit} refreshes",
            HolderStepKind.Deletion => $"{Number}: {UpperUnit} is deleted",
            _ => $"{Number}: {UpperUnit}'s query returns [{string.Join(", ", Items.Select(item => item.ReferenceId))}]",
        };
    }

    /// <summary>
    /// A generated run: two or three upper units, one to four items, thirty steps. A unit is deleted only while another is
    /// left. Every query change gives its items a new name, so the name an item shows says which query wrote it last.
    /// </summary>
    internal sealed class HolderSteps
    {
        private static readonly string[] Names = ["Atlas", "Beacon", "Comet"];

        private HolderSteps(IReadOnlyList<string> upperUnitNames, IReadOnlyList<HolderStep> all)
        {
            UpperUnitNames = upperUnitNames;
            All = all;
        }

        public IReadOnlyList<string> UpperUnitNames { get; }

        public IReadOnlyList<HolderStep> All { get; }

        public static HolderSteps Generated(int seed)
        {
            var random = new Random(seed);
            var names = Names.Take(random.Next(2, 4)).ToList();
            var items = Enumerable.Range(1, random.Next(1, 5)).Select(number => $"ITM-{number}").ToList();
            var live = new List<string>(names);
            var version = 0;
            var steps = new List<HolderStep>();

            foreach (var name in names)
            {
                steps.Add(new HolderStep(steps.Count + 1, HolderStepKind.QueryChanges, name, SomeOf(items, name, ++version, random)));
            }

            while (steps.Count < 30)
            {
                var unit = live[random.Next(live.Count)];
                var roll = random.Next(100);
                if (roll < 50)
                {
                    steps.Add(new HolderStep(steps.Count + 1, HolderStepKind.Refresh, unit, []));
                }
                else if (roll < 88 || live.Count == 1)
                {
                    steps.Add(new HolderStep(steps.Count + 1, HolderStepKind.QueryChanges, unit, SomeOf(items, unit, ++version, random)));
                }
                else
                {
                    live.Remove(unit);
                    steps.Add(new HolderStep(steps.Count + 1, HolderStepKind.Deletion, unit, []));
                }
            }

            return new HolderSteps(names, steps);
        }

        public string Trace(HolderStep upTo) => string.Join(" | ", All.TakeWhile(step => step.Number <= upTo.Number));

        private static List<QueriedItem> SomeOf(List<string> items, string unit, int version, Random random)
            => [.. items.Where(_ => random.Next(2) == 0).Select(item => new QueriedItem(item, $"{item} as {unit} read it in version {version}"))];
    }

    /// <summary>
    /// The reference model: what each unit's query returns now, what it claimed at its last refresh, and who holds each
    /// item under which name. A refresh releases the unit's items its query no longer returns, takes every returned item
    /// nobody holds, and writes the items it holds; a deletion releases everything the unit held.
    /// </summary>
    internal sealed class HolderModel
    {
        private readonly Dictionary<string, List<QueriedItem>> queries = [];

        private readonly Dictionary<string, HashSet<string>> claims = [];

        private readonly Dictionary<string, string> holders = [];

        private readonly Dictionary<string, string> names = [];

        private readonly List<string> live;

        public HolderModel(IReadOnlyList<string> upperUnits)
        {
            live = [.. upperUnits];
            foreach (var unit in upperUnits)
            {
                queries[unit] = [];
                claims[unit] = [];
            }
        }

        public const string Shared = "two upper units return the same item";

        public const string HolderDeleted = "the holder is deleted";

        public const string HolderDropsIt = "the holder's query stops returning it";

        public static readonly string[] EveryCase = [Shared, HolderDeleted, HolderDropsIt];

        private readonly HashSet<string> casesReached = [];

        public IReadOnlyList<string> LiveUpperUnits => live;

        public IReadOnlyCollection<string> CasesReached => casesReached;

        public QueriedItem[] QueryOf(string unit) => [.. queries[unit]];

        public void Take(HolderStep step)
        {
            switch (step.Kind)
            {
                case HolderStepKind.QueryChanges:
                    queries[step.UpperUnit] = [.. step.Items];
                    break;
                case HolderStepKind.Refresh:
                    Refresh(step.UpperUnit);
                    break;
                case HolderStepKind.Deletion:
                    live.Remove(step.UpperUnit);
                    claims.Remove(step.UpperUnit);
                    foreach (var item in holders.Where(pair => pair.Value == step.UpperUnit).Select(pair => pair.Key).ToList())
                    {
                        casesReached.Add(HolderDeleted);
                        holders.Remove(item);
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(step), step.Kind, "A step the generator does not make.");
            }
        }

        public List<string> HeldBy(string unit)
            => [.. holders.Where(pair => pair.Value == unit).Select(pair => $"{pair.Key} {names[pair.Key]}").Order(StringComparer.Ordinal)];

        public List<string> HeldElsewhereFor(string unit)
            => [.. claims[unit].Where(item => holders.TryGetValue(item, out var holder) && holder != unit)
                .Order(StringComparer.Ordinal).Select(item => $"{item} held by {holders[item]}")];

        private void Refresh(string unit)
        {
            var returned = queries[unit];
            foreach (var item in holders.Where(pair => pair.Value == unit && returned.All(each => each.ReferenceId != pair.Key)).Select(pair => pair.Key).ToList())
            {
                casesReached.Add(HolderDropsIt);
                holders.Remove(item);
            }

            foreach (var item in returned)
            {
                if (holders.TryGetValue(item.ReferenceId, out var holder) && holder != unit)
                {
                    casesReached.Add(Shared);
                }

                if (!holders.ContainsKey(item.ReferenceId))
                {
                    holders[item.ReferenceId] = unit;
                }

                if (holders[item.ReferenceId] == unit)
                {
                    names[item.ReferenceId] = item.Name;
                }
            }

            claims[unit] = [.. returned.Select(item => item.ReferenceId)];
        }
    }

    internal static class SqliteFiles
    {
        public static void Delete(string databaseFile)
        {
            foreach (var file in new[] { databaseFile, $"{databaseFile}-wal", $"{databaseFile}-shm", $"{databaseFile}-journal" })
            {
                File.Delete(file);
            }
        }
    }
}
