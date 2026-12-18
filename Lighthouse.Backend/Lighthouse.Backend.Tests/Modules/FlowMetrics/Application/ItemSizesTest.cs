using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    public class ItemSizesTest
    {
        private static readonly LevelId Programs = LevelId.FromNumber(3);

        [Test]
        public async Task An_item_above_the_Teams_without_children_has_size_zero()
        {
            var change = AnItemOnTheProgramLevel(1);

            var sizes = await TheItemSizes(new Dictionary<int, IReadOnlyList<Feature>> { [1] = [] }).Of([change]);

            Assert.That(sizes[change], Is.Zero);
        }

        [Test]
        public async Task A_child_linked_twice_to_its_parent_is_counted_once()
        {
            var change = AnItemOnTheProgramLevel(1);
            var epic = new Feature { Id = 10, ReferenceId = "E-10" };
            var otherEpic = new Feature { Id = 11, ReferenceId = "E-11" };

            var sizes = await TheItemSizes(new Dictionary<int, IReadOnlyList<Feature>> { [1] = [epic, epic, otherEpic] }).Of([change]);

            Assert.That(sizes[change], Is.EqualTo(2));
        }

        private static Feature AnItemOnTheProgramLevel(int id)
        {
            var program = new Portfolio { Name = "Payments" };
            program.PlaceOnUpperLevel(Programs);
            var item = new Feature { Id = id, ReferenceId = $"C-{id}" };
            item.UpperUnits.Add(program);
            item.AddOrUpdateWorkForTeam(new Team { Id = 7, Name = "Squad" }, 0, 5);
            return item;
        }

        private static ItemSizes TheItemSizes(IReadOnlyDictionary<int, IReadOnlyList<Feature>> children)
        {
            var work = new Mock<IFeatureWorkReader>();
            work.Setup(reader => reader.ChildrenOf(It.IsAny<IReadOnlyCollection<int>>())).ReturnsAsync(children);
            var structure = new Mock<IOrganisationStructureQuery>();
            structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureRead.Migrated(new OrganisationStructureView([
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Epic", "Epics"),
                new LevelView(Programs, 3, "Program", "Programs", "Change", "Changes"),
            ])));
            return new ItemSizes(work.Object, structure.Object);
        }
    }
}
