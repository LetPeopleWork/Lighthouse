using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The stored levels and connection lists, read as views for other modules.</summary>
    [TestFixture]
    public class OrganisationStructureQueryTest
    {
        private static T[] Values<T>(params T[] items) => items;

        private readonly Mock<IOrganisationStructureStore> structureStore = new();
        private readonly Mock<IConnectionMappingStore> mappingStore = new();

        private OrganisationStructureQuery Subject()
            => new(structureStore.Object, mappingStore.Object, Mock.Of<IUpgradeNoteSources>(), Mock.Of<IUpgradeNoteDismissalStore>());

        [Test]
        public async Task Before_the_first_upgrade_the_structure_reads_as_not_migrated()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);

            Assert.That(await Subject().Structure(CancellationToken.None), Is.TypeOf<StructureRead.NotMigrated>());
        }

        [Test]
        public async Task The_stored_levels_read_with_all_their_names_from_the_one_where_the_work_is_done()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>()))
                .ReturnsAsync(OrganisationStructure.Seed(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes")));

            var read = await Subject().Structure(CancellationToken.None);

            Assert.That((read as StructureRead.Migrated)?.Structure.Levels, Is.EqualTo(new[]
            {
                new LevelView("Team", 1, "Squad", "Squads", "Ticket", "Tickets"),
                new LevelView("Portfolio", 2, "Programme", "Programmes", "Outcome", "Outcomes"),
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
    }
}
