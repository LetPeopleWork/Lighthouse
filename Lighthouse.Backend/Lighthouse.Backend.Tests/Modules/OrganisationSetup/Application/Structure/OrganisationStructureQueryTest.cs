using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The stored levels and connection lists, read as views for other modules.</summary>
    [TestFixture]
    public class OrganisationStructureQueryTest
    {
        private static T[] Values<T>(params T[] items) => items;

        private Mock<IOrganisationStructureStore> structureStore = null!;
        private Mock<IConnectionMappingStore> mappingStore = null!;
        private Mock<IUpgradeNoteSources> noteSources = null!;
        private Mock<IUpgradeNoteDismissalStore> dismissalStore = null!;

        // NUnit keeps one instance per fixture, so each test gets fresh doubles rather than the calls of the one before.
        [SetUp]
        public void GiveEachTestItsOwnStores()
        {
            structureStore = new Mock<IOrganisationStructureStore>();
            mappingStore = new Mock<IConnectionMappingStore>();
            noteSources = new Mock<IUpgradeNoteSources>();
            dismissalStore = new Mock<IUpgradeNoteDismissalStore>();
        }

        private OrganisationStructureQuery Subject()
            => new(structureStore.Object, mappingStore.Object, noteSources.Object, dismissalStore.Object, NoUnits(), Mock.Of<IConnectionReader>());

        private static ILevelUnitCount NoUnits() => Mock.Of<ILevelUnitCount>();

        private void GivenTheLevelsAreBuilt()
            => structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>()))
                .ReturnsAsync(OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features")));

        private void GivenTheConnections(IReadOnlyDictionary<int, string> names, IReadOnlyList<UnitReadingNoTypes> unitsReadingNoTypes, params ConnectionMapping[] mappings)
        {
            noteSources.Setup(sources => sources.ConnectionNames(It.IsAny<CancellationToken>())).ReturnsAsync(names);
            noteSources.Setup(sources => sources.UnitsReadingNoTypes(It.IsAny<CancellationToken>())).ReturnsAsync(unitsReadingNoTypes);
            dismissalStore.Setup(store => store.All(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<(int ConnectionId, string Type)>());
            mappingStore.Setup(store => store.All(It.IsAny<CancellationToken>())).ReturnsAsync(mappings);
        }

        [Test]
        public async Task Before_the_first_upgrade_the_structure_reads_as_not_migrated()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);

            Assert.That(await Subject().Structure(CancellationToken.None), Is.TypeOf<StructureRead.NotMigrated>());
        }

        [Test]
        public async Task Before_the_first_upgrade_no_unit_is_counted_until_a_count_is_asked()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);
            var counts = new Mock<ILevelUnitCount>();
            counts.Setup(count => count.UnitsOn(It.IsAny<LevelId>(), It.IsAny<CancellationToken>())).ReturnsAsync(2);

            var read = await new OrganisationStructureQuery(structureStore.Object, mappingStore.Object, noteSources.Object, dismissalStore.Object, counts.Object, Mock.Of<IConnectionReader>()).Structure(CancellationToken.None);

            counts.Verify(count => count.UnitsOn(It.IsAny<LevelId>(), It.IsAny<CancellationToken>()), Times.Never);
            Assert.That(await read.UnitCountOf(LevelId.Portfolio, CancellationToken.None), Is.EqualTo(2));
            counts.Verify(count => count.UnitsOn(It.IsAny<LevelId>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task Before_the_first_upgrade_the_Teams_and_the_Portfolios_are_counted()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);
            var counts = new Mock<ILevelUnitCount>();
            counts.Setup(count => count.UnitsOn(LevelId.Team, It.IsAny<CancellationToken>())).ReturnsAsync(3);
            counts.Setup(count => count.UnitsOn(LevelId.Portfolio, It.IsAny<CancellationToken>())).ReturnsAsync(5);

            var read = await new OrganisationStructureQuery(structureStore.Object, mappingStore.Object, noteSources.Object, dismissalStore.Object, counts.Object, Mock.Of<IConnectionReader>()).Structure(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(await read.UnitCountOf(LevelId.Team, CancellationToken.None), Is.EqualTo(3));
                Assert.That(await read.UnitCountOf(LevelId.Portfolio, CancellationToken.None), Is.EqualTo(5));
            }
        }

        [Test]
        public async Task The_stored_levels_read_with_all_their_names_from_the_one_where_the_work_is_done()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>()))
                .ReturnsAsync(OrganisationStructure.Seed(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes")));

            var read = await Subject().Structure(CancellationToken.None);

            Assert.That((read as StructureRead.Migrated)?.Structure.Levels, Is.EqualTo(new[]
            {
                new LevelView(LevelId.Team, 1, "Squad", "Squads", "Ticket", "Tickets"),
                new LevelView(LevelId.Portfolio, 2, "Programme", "Programmes", "Outcome", "Outcomes"),
            }));
        }

        [Test]
        public async Task Each_connection_reads_its_types_per_level_and_the_types_on_both()
        {
            mappingStore.Setup(store => store.All(It.IsAny<CancellationToken>())).ReturnsAsync(new[]
            {
                ConnectionMapping.From(4, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story", "Epic"], [LevelId.Portfolio] = ["Epic"] }),
            });

            var view = (await Subject().Mappings(CancellationToken.None)).Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(view.ConnectionId, Is.EqualTo(4));
                Assert.That(view.TypesByLevel.Keys, Is.EquivalentTo(Values("Team", "Portfolio")));
                Assert.That(view.TypesByLevel["Team"], Is.EqualTo(Values("Story", "Epic")));
                Assert.That(view.TypesByLevel["Portfolio"], Is.EqualTo(Values("Epic")));
                Assert.That(view.TypesOnBothLevels, Is.EqualTo(Values("Epic")));
            }
        }

        [Test]
        public async Task Before_the_first_upgrade_no_level_is_mapped_by_any_connection()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);

            Assert.That(await Subject().ConnectionsMappingEachLevel(CancellationToken.None), Is.Empty);
        }

        [Test]
        public async Task Each_level_reads_in_its_order_with_the_names_of_the_connections_that_map_it_in_alphabetical_order()
        {
            GivenTheLevelsAreBuilt();
            var connections = new Mock<IConnectionReader>();
            connections.Setup(reader => reader.All()).Returns(
            [
                new WorkTrackingSystemConnection { Id = 1, Name = "Zeta", WorkTrackingSystem = WorkTrackingSystems.Jira },
                new WorkTrackingSystemConnection { Id = 2, Name = "Alpha", WorkTrackingSystem = WorkTrackingSystems.Jira },
            ]);
            GivenTheConnections(new Dictionary<int, string>(), [],
                ConnectionMapping.From(1, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story"], [LevelId.Portfolio] = ["Epic"] }),
                ConnectionMapping.From(2, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story"], [LevelId.Portfolio] = ["Epic"] }));
            var subject = new OrganisationStructureQuery(structureStore.Object, mappingStore.Object, noteSources.Object, dismissalStore.Object, NoUnits(), connections.Object);

            var read = await subject.ConnectionsMappingEachLevel(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read.Select(level => level.Level), Is.EqualTo(new[] { LevelId.Team, LevelId.Portfolio }));
                Assert.That(read[0].ConnectionNames, Is.EqualTo(Values("Alpha", "Zeta")));
                Assert.That(read[1].ConnectionNames, Is.EqualTo(Values("Alpha", "Zeta")));
            }
        }

        [Test]
        public async Task A_level_lists_only_the_connections_that_fill_it_and_map_types_on_it_and_one_without_a_stored_mapping_counts_by_its_defaults()
        {
            GivenTheLevelsAreBuilt();
            var connections = new Mock<IConnectionReader>();
            connections.Setup(reader => reader.All()).Returns(
            [
                new WorkTrackingSystemConnection { Id = 1, Name = "Stored on Teams only", WorkTrackingSystem = WorkTrackingSystems.Jira },
                new WorkTrackingSystemConnection { Id = 2, Name = "Fresh", WorkTrackingSystem = WorkTrackingSystems.Jira },
                new WorkTrackingSystemConnection { Id = 3, Name = "Service desk", WorkTrackingSystem = WorkTrackingSystems.ServiceNow },
            ]);
            GivenTheConnections(new Dictionary<int, string>(), [],
                ConnectionMapping.From(1, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story"] }),
                ConnectionMapping.From(3, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Incident"], [LevelId.Portfolio] = ["Problem"] }));
            var subject = new OrganisationStructureQuery(structureStore.Object, mappingStore.Object, noteSources.Object, dismissalStore.Object, NoUnits(), connections.Object);

            var read = await subject.ConnectionsMappingEachLevel(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(read[0].ConnectionNames, Is.EqualTo(Values("Fresh", "Service desk", "Stored on Teams only")));
                Assert.That(read[1].ConnectionNames, Is.EqualTo(Values("Fresh")));
            }
        }

        [Test]
        public async Task Before_the_first_upgrade_there_are_no_upgrade_notes_and_nothing_else_is_read()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);

            var notes = await Subject().UpgradeNotes(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(notes.NeedsItemTypes, Is.Empty);
                Assert.That(notes.TypesOnBothLevels, Is.Empty);
                mappingStore.VerifyNoOtherCalls();
                noteSources.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task The_notes_name_every_item_the_upgrade_moved_with_the_unit_that_lost_it_its_holder_and_the_Deliveries_it_left()
        {
            GivenTheLevelsAreBuilt();
            GivenTheConnections(new Dictionary<int, string>(), []);
            noteSources.Setup(sources => sources.MovedItems(It.IsAny<CancellationToken>())).ReturnsAsync(
            [
                new MovedItemNote("CHK-1", "One-click checkout", "Growth", "Payments", ["Spring release"]),
                new MovedItemNote("CHK-3", "Search", "Growth", "Payments", []),
            ]);

            var notes = await Subject().UpgradeNotes(CancellationToken.None);

            Assert.That(
                notes.MovedItems.Select(note => $"{note.ReferenceId} {note.ItemName}: lost by {note.LostByName}, held by {note.HolderName}, left [{string.Join(", ", note.LeftDeliveries)}]"),
                Is.EqualTo(Values("CHK-1 One-click checkout: lost by Growth, held by Payments, left [Spring release]", "CHK-3 Search: lost by Growth, held by Payments, left []")),
                "WHAT: the upgrade notes do not name the items the upgrade moved. WHY: only these notes tell a System Admin which unit lost an item and which Delivery it left. HOW: pass on every moved item the stored notes hold.");
        }

        [Test]
        public async Task A_unit_whose_connection_no_longer_exists_reads_with_no_connection_name()
        {
            GivenTheLevelsAreBuilt();
            GivenTheConnections(new Dictionary<int, string>(), [new UnitReadingNoTypes(LevelId.Team, 3, "Platform", 9)]);

            var notes = await Subject().UpgradeNotes(CancellationToken.None);

            Assert.That(notes.NeedsItemTypes, Is.EqualTo(new[] { new NeedsItemTypesNote(LevelId.Team, 3, "Platform", null) }),
                "WHAT: a unit whose connection 9 is gone was named with a connection name. WHY: the box would then read empty brackets after the unit. HOW: leave the connection name out (null) when the connection no longer exists.");
        }

        [Test]
        public async Task A_type_on_both_levels_of_a_connection_that_no_longer_exists_is_not_a_note()
        {
            GivenTheLevelsAreBuilt();
            GivenTheConnections(
                new Dictionary<int, string> { [4] = "Jira" },
                [],
                ConnectionMapping.From(4, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Epic"], [LevelId.Portfolio] = ["Epic"] }),
                ConnectionMapping.From(9, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story"], [LevelId.Portfolio] = ["Story"] }));

            var notes = await Subject().UpgradeNotes(CancellationToken.None);

            Assert.That(notes.TypesOnBothLevels, Is.EqualTo(new[] { new TypeOnBothLevelsNote(4, "Jira", "Epic") }),
                "WHAT: connection 9 is gone and still had a line for Story. WHY: the box would read \"On , Story is ...\" about a connection nobody can open. HOW: leave out the type lines of a connection that no longer exists.");
        }

        [Test]
        public async Task The_types_one_connection_lists_on_both_levels_read_in_alphabetical_order_not_in_the_mappings_order()
        {
            GivenTheLevelsAreBuilt();
            GivenTheConnections(
                new Dictionary<int, string> { [4] = "Jira" },
                [],
                ConnectionMapping.From(4, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story", "Epic"], [LevelId.Portfolio] = ["Epic", "Story"] }));

            var notes = await Subject().UpgradeNotes(CancellationToken.None);

            Assert.That(notes.TypesOnBothLevels, Is.EqualTo(new[]
            {
                new TypeOnBothLevelsNote(4, "Jira", "Epic"),
                new TypeOnBothLevelsNote(4, "Jira", "Story"),
            }));
        }

        [Test]
        public async Task A_built_structure_reads_the_unit_count_of_each_of_its_levels()
        {
            GivenTheLevelsAreBuilt();
            var counts = new Mock<ILevelUnitCount>();
            counts.Setup(count => count.UnitsOn(LevelId.Team, It.IsAny<CancellationToken>())).ReturnsAsync(3);
            counts.Setup(count => count.UnitsOn(LevelId.Portfolio, It.IsAny<CancellationToken>())).ReturnsAsync(5);

            var read = await new OrganisationStructureQuery(structureStore.Object, mappingStore.Object, noteSources.Object, dismissalStore.Object, counts.Object, Mock.Of<IConnectionReader>()).Structure(CancellationToken.None);

            Assert.That((read as StructureRead.Migrated)?.Structure.Levels.Select(level => level.UnitCount), Is.EqualTo(Values(3, 5)));
        }

        [Test]
        public async Task The_notes_read_by_connection_name_then_unit_name_and_a_dismissed_type_hides_only_its_own_connection()
        {
            GivenTheLevelsAreBuilt();
            GivenTheConnections(
                new Dictionary<int, string> { [1] = "Alpha", [2] = "Beta" },
                [new UnitReadingNoTypes(LevelId.Team, 10, "Zed", 2), new UnitReadingNoTypes(LevelId.Team, 11, "Ann", 2), new UnitReadingNoTypes(LevelId.Team, 12, "Mid", 1)],
                ConnectionMapping.From(2, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Epic"], [LevelId.Portfolio] = ["Epic"] }),
                ConnectionMapping.From(1, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Epic", "Story"], [LevelId.Portfolio] = ["Epic", "Story"] }));
            dismissalStore.Setup(store => store.All(It.IsAny<CancellationToken>())).ReturnsAsync(new[] { (1, "Epic") });

            var notes = await Subject().UpgradeNotes(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(notes.NeedsItemTypes.Select(note => note.UnitName), Is.EqualTo(Values("Mid", "Ann", "Zed")));
                Assert.That(notes.TypesOnBothLevels, Is.EqualTo(new[]
                {
                    new TypeOnBothLevelsNote(1, "Alpha", "Story"),
                    new TypeOnBothLevelsNote(2, "Beta", "Epic"),
                }));
            }
        }
    }
}
