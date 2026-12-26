using Lighthouse.Backend.Modules.FlowMetrics.Application;
using System.Security.Claims;
using Lighthouse.Backend.API;
using Lighthouse.Backend.API.DTO;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Access.Application;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.Forecasting;
using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.WorkItems.Application.Dependencies;
using Lighthouse.Backend.Modules.WorkItems.Domain.Dependencies;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Seeding;
using Lighthouse.Backend.Services.Implementation;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup;
using Lighthouse.Backend.Services.Interfaces;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.Acceptance.OneStructure;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace Lighthouse.Backend.Tests.Acceptance.UnitsOnAnyLevel
{
    /// <summary>
    /// Each unit's list counts the items that have no parent on the next level up, and still lists every one of them. An
    /// item has a parent when its parent reference is not empty and a unit on the next level up holds an item with that
    /// reference; a reference nobody holds, or one held only two levels up, is no parent. The unit on the top level has
    /// no level above, so it carries no count.
    ///
    /// The installation is the upgrade fixture's, with a level of Programs, whose items are Changes, and a level of
    /// Value Streams above it. The Checkout Initiative holds five Epics: two under the Change Portal, one under a
    /// reference nobody holds, one under the Value Stream Growth only, and one with no parent. The Digital Program holds
    /// the Changes Portal, which sits under Growth, and Archive, which has no parent; Growth holds that Value Stream.
    /// </summary>
    [TestFixture]
    public class ItemsWithoutParentTest
    {
        private const string Jira = "letpeoplework.atlassian.net";

        private const int GeneratedLists = 300;

        private const int Seed = 6844;

        private static readonly DateOnly Today = new(2026, 12, 1);

        private static readonly LevelId TheLeaf = LevelId.Team;

        private static readonly LevelId Initiatives = LevelId.Portfolio;

        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private static readonly LevelNames ProgramNames = new("Program", "Programs", "Change", "Changes");

        private static readonly LevelNames ValueStreamNames = new("Value Stream", "Value Streams", "Capability", "Capabilities");

        private static readonly string[] BothChanges = ["CH-1", "CH-2"];

        private static readonly string[] OnlyTheValueStream = ["VS-1"];

        private static readonly string[] AllFiveEpics = ["EP-1", "EP-2", "EP-3", "EP-4", "EP-5"];

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task GiveTheScenarioItsInstallation()
        {
            var queue = new QueueThatRunsAtOnce();
            harness = new ServicePortHarness(services =>
            {
                UnitServicesAsTheProductBuildsThem.Register(services, [], queue, new UnitEventsSeen(), new ForecastsAskedFor());
                services.AddLeafCapacity();
                services.AddDefaultSizeGuess();
                services.AddForecastFingerprint();
                UpgradeFixture.RegisterTheForecastingInstallation(services, Today);
                services.AddScoped<IUnitDirectory, UnitDirectory>();
            });
            queue.RunIn(harness.NewScope);

            await GivenTheInstallationHasProgramsAndValueStreams();
            GivenTheItemsOfTheUnits();
        }

        [TearDown]
        public void RemoveTheScenariosDatabase() => harness.Dispose();

        [Test]
        public async Task The_Initiative_lists_all_five_Epics_and_counts_the_three_without_a_parent_on_the_next_level()
        {
            var list = await WhenTheListOf("Checkout");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(
                    list.Features.Select(row => row.ReferenceId).Order(StringComparer.Ordinal),
                    Is.EqualTo(AllFiveEpics),
                    "WHAT: the list does not hold all five Epics. WHY: the count never hides an item, so an Epic without a parent is listed like any other. HOW: count the items without a parent and keep every item in the list.");
                Assert.That(
                    list.WithoutParent,
                    Is.EqualTo(3),
                    "WHAT: the Initiative counts another number than 3 Epics without a parent on the next level. WHY: only an Epic whose parent reference is held by a unit on the next level up has a parent; an empty reference, a reference nobody holds and one held only two levels up are no parent. HOW: count the items whose parent reference is empty or not held on the next level up.");
            }
        }

        [Test]
        public async Task The_Program_counts_the_Changes_without_a_parent_on_the_Value_Stream_level()
        {
            var list = await WhenTheListOf("Digital");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.Features.Select(row => row.ReferenceId).Order(StringComparer.Ordinal), Is.EqualTo(BothChanges), "The Program must list both of its Changes.");
                Assert.That(
                    list.WithoutParent,
                    Is.EqualTo(1),
                    "WHAT: the Program counts another number than 1 Change without a parent. WHY: Archive has no parent, and Portal sits under a Value Stream a unit on the next level up holds. HOW: ask the level above the Program, not the level of the Initiatives.");
            }
        }

        [Test]
        public async Task The_unit_on_the_top_level_carries_no_count()
        {
            var list = await WhenTheListOf("Growth");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(list.Features.Select(row => row.ReferenceId), Is.EqualTo(OnlyTheValueStream), "The top unit must still list its item.");
                Assert.That(
                    list.WithoutParent,
                    Is.Null,
                    "WHAT: the unit on the top level carries a count. WHY: there is no level above it, so no item can lack a parent there and the page shows no note. HOW: leave the count out when the unit's level has no level above.");
            }
        }

        [Test]
        public void An_item_with_no_parent_or_a_parent_held_only_two_levels_up_has_no_parent_on_the_next_level()
        {
            var held = BothChanges;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(AnItemUnder(string.Empty).HasParentIn(held), Is.False, "An item with an empty parent reference has no parent.");
                Assert.That(AnItemUnder("VS-1").HasParentIn(held), Is.False, "An item whose parent is held two levels up only has no parent on the next level.");
                Assert.That(AnItemUnder("CH-2").HasParentIn(held), Is.True, "An item whose parent is held on the next level up has a parent.");
            }
        }

        /// <summary>L9, F903 and F904: the count of items without a parent equals a plain filter over the held references.</summary>
        [Test]
        public void The_count_of_items_without_a_parent_equals_the_items_whose_reference_is_empty_or_not_held()
        {
            var random = new Random(Seed);

            for (var index = 0; index < GeneratedLists; index++)
            {
                var held = Enumerable.Range(0, random.Next(0, 11)).Select(position => $"HELD-{position}").ToList();
                var heldOnAnotherLevel = Enumerable.Range(0, random.Next(0, 6)).Select(position => $"ANOTHER-LEVEL-{position}").ToList();
                var items = Enumerable.Range(0, random.Next(0, 41)).Select(_ => AnItemUnder(AParentReference(random, held, heldOnAnotherLevel))).ToList();

                var withoutParent = items.Count(item => !item.HasParentIn(held));

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(withoutParent, Is.EqualTo(PlainCount(items, held)), $"WHAT: list {index} of seed {Seed} counts {withoutParent} items without a parent, a plain filter finds {PlainCount(items, held)}. WHY: an item has a parent only when its parent reference is not empty and held on the next level up, and one held on another level is no parent. HOW: decide it from the item's own parent reference and the references held on the next level up.");
                    Assert.That(withoutParent, Is.LessThanOrEqualTo(items.Count), $"List {index} of seed {Seed} counts more items than it holds.");
                }

                var remaining = items.ToList();
                var countBefore = withoutParent;
                while (remaining.Count > 0)
                {
                    remaining.RemoveAt(random.Next(remaining.Count));
                    var countAfter = remaining.Count(item => !item.HasParentIn(held));

                    using (Assert.EnterMultipleScope())
                    {
                        Assert.That(countAfter, Is.EqualTo(PlainCount(remaining, held)), $"List {index} of seed {Seed} with {remaining.Count} items left must still count what a plain filter counts.");
                        Assert.That(countBefore - countAfter, Is.InRange(0, 1), $"List {index} of seed {Seed}: taking one item away must lower the count by 0 or 1, not {countBefore - countAfter}.");
                    }

                    countBefore = countAfter;
                }
            }
        }

        private static int PlainCount(List<Feature> items, List<string> held)
            => items.Count(item => item.ParentReferenceId.Length == 0 || !held.Contains(item.ParentReferenceId));

        // --- Given ---

        private async Task GivenTheInstallationHasProgramsAndValueStreams()
        {
            using (var scope = harness.NewScope())
            {
                UpgradeFixture.WriteTheInstallation(scope.ServiceProvider, Today);
            }

            using (var starting = harness.NewScope())
            {
                await starting.ServiceProvider.GetRequiredService<TerminologySeeder>().Seed();
                foreach (var seeder in starting.ServiceProvider.GetServices<ISeeder>())
                {
                    await seeder.Seed();
                }
            }

            await GivenALevelWasAddedOnTop(ProgramNames);
            await GivenALevelWasAddedOnTop(ValueStreamNames);
            await GivenTheTypesTicked(new Dictionary<LevelId, IReadOnlyList<string>>
            {
                [TheLeaf] = ["User Story", "Bug"],
                [Initiatives] = ["Epic"],
                [Programs] = ["Change"],
                [ValueStreams] = ["Story"],
            });
            await GivenAUnitWasCreatedOn(Programs, "Digital", "Change");
            await GivenAUnitWasCreatedOn(ValueStreams, "Growth", "Story");
        }

        private async Task GivenALevelWasAddedOnTop(LevelNames names)
        {
            using var scope = harness.NewScope();
            var outcome = await scope.ServiceProvider.GetRequiredService<ILevelAdministration>().AddLevelOnTop(names);
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.Done>(), $"a level of {names.UnitPlural} must be added on top before the scenario's step; the add answered {outcome}");
        }

        private async Task GivenTheTypesTicked(Dictionary<LevelId, IReadOnlyList<string>> typesByLevel)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(candidate => candidate.Name == Jira).Id;
            await scope.ServiceProvider.GetRequiredService<IConnectionMappingStore>()
                .Save(ConnectionMapping.From(connection, typesByLevel), CancellationToken.None);
        }

        private async Task GivenAUnitWasCreatedOn(LevelId level, string name, string type)
        {
            using var scope = harness.NewScope();
            var connection = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().WorkTrackingSystemConnections.Single(candidate => candidate.Name == Jira).Id;
            var unit = new Portfolio
            {
                Name = name,
                WorkTrackingSystemConnectionId = connection,
                DataRetrievalValue = TrackerRecords.CheckoutQuery,
                WorkItemTypes = [type],
                ToDoStates = ["To Do"],
                DoingStates = ["In Progress"],
                DoneStates = ["Done"],
            };
            var outcome = await scope.ServiceProvider.GetRequiredService<IUnitLifecycle>().CreateUpperUnit(level, unit, CancellationToken.None);
            Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>(), $"the unit {name} must be created on {level} before the scenario's step; the create answered {outcome}");
        }

        private void GivenTheItemsOfTheUnits()
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var units = context.Portfolios.ToDictionary(unit => unit.Name);

            context.Features.AddRange(
                AnItem("EP-1", "CH-1", units["Checkout"]),
                AnItem("EP-2", "CH-1", units["Checkout"]),
                AnItem("EP-3", "NOBODY-9", units["Checkout"]),
                AnItem("EP-4", "VS-1", units["Checkout"]),
                AnItem("EP-5", string.Empty, units["Checkout"]),
                AnItem("CH-1", "VS-1", units["Digital"]),
                AnItem("CH-2", string.Empty, units["Digital"]),
                AnItem("VS-1", string.Empty, units["Growth"]));
            context.SaveChanges();
            StoredItemHolders.GiveEachClaimedItemItsHolderNow(context);
        }

        // --- When ---

        private async Task<FeatureListDto> WhenTheListOf(string unitName)
        {
            using var scope = harness.NewScope();
            var services = scope.ServiceProvider;
            var unitId = services.GetRequiredService<LighthouseAppContext>().Portfolios.Single(unit => unit.Name == unitName).Id;

            var read = await TheFeatureListService(services).ForUpperUnitAsync(new ClaimsPrincipal(), unitId, CancellationToken.None);

            return await ActivatorUtilities.CreateInstance<FeatureListRows>(services).Of(read);
        }

        // The unit feature list service of the product, with the structure it asks for; the rights, the order and the Teams' active work are doubles that allow everything.
        private static FeatureListService TheFeatureListService(IServiceProvider services)
        {
            var listReader = services.GetRequiredService<IFeatureListReader>();
            var rights = new Mock<IRbacAdministrationService>();
            rights.Setup(service => service.GetReadableUpperUnitIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> asked, CancellationToken _) => [.. asked]);
            rights.Setup(service => service.GetReadableTeamIdsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IEnumerable<int> ids, CancellationToken _) => ids.ToArray());
            var positions = new Mock<IFeaturePositionMap>();
            positions.Setup(map => map.GetAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<int, int>());
            var moves = new Mock<IFeatureMoveAuthorization>();
            moves.Setup(authorization => authorization.GetVerdictsAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<IReadOnlyCollection<Feature>>(), It.IsAny<ISet<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClaimsPrincipal _, IReadOnlyCollection<Feature> requested, ISet<int> _, CancellationToken _) => requested.ToDictionary(feature => feature.Id, _ => FeatureMoveVerdict.Allowed));
            var decision = new DependencyDecision(new DependencyHonourPolicy(), Mock.Of<ILicenseService>(licence => licence.CanUsePremiumFeatures()));
            var units = services.GetRequiredService<IUnitReader>();
            var metrics = new Mock<IWorkOnFeatures>();
            metrics.Setup(service => service.InProgressReferences(It.IsAny<Team>(), It.IsAny<DateTime>())).Returns([]);

            return ActivatorUtilities.CreateInstance<FeatureListService>(
                services,
                listReader,
                rights.Object,
                positions.Object,
                moves.Object,
                new FeatureDependencyRendering(listReader, rights.Object, decision, services.GetRequiredService<IItemForecastReader>()),
                new FeatureListActiveWork(metrics.Object, rights.Object, services.GetRequiredService<ILighthouseClock>(), units),
                new FeatureListOwners(units));
        }

        // --- Fixture builders ---

        private static string AParentReference(Random random, List<string> held, List<string> heldOnAnotherLevel)
            => random.Next(4) switch
            {
                0 => string.Empty,
                1 when held.Count > 0 => held[random.Next(held.Count)],
                2 when heldOnAnotherLevel.Count > 0 => heldOnAnotherLevel[random.Next(heldOnAnotherLevel.Count)],
                _ => $"UNHELD-{random.Next(5)}",
            };

        private static Feature AnItemUnder(string parentReference)
            => new(new WorkItemBase
            {
                ReferenceId = "ITEM",
                Name = "Item",
                Type = "Epic",
                ParentReferenceId = parentReference,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = "ITEM",
            }, []);

        private static Feature AnItem(string reference, string parentReference, Portfolio unit)
        {
            var item = new Feature(new WorkItemBase
            {
                ReferenceId = reference,
                Name = $"Item {reference}",
                Type = "Epic",
                ParentReferenceId = parentReference,
                State = "In Progress",
                StateCategory = StateCategories.Doing,
                Order = reference,
            }, []);
            item.UpperUnits.Add(unit);
            return item;
        }
    }
}
