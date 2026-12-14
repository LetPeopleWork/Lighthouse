using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units
{
    /// <summary>An upper unit is committed together with the structure's compare-and-set, so its level cannot vanish under it.</summary>
    [TestFixture]
    public class UpperUnitCreateOnTheStructureTest
    {
        private Mock<IUnitStore> unitStore = null!;
        private Mock<IOrganisationStructureStore> structureStore = null!;

        [SetUp]
        public void SetUp()
        {
            unitStore = new Mock<IUnitStore>();
            structureStore = new Mock<IOrganisationStructureStore>();
        }

        [Test]
        public async Task An_upper_unit_is_not_created_on_the_leaf_level()
        {
            var outcome = await Subject().CreateUpperUnit(LevelId.Team, new Portfolio { Name = "Checkout Revamp" }, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.LevelNotFound(LevelId.Team)));
                unitStore.Verify(store => store.Add(It.IsAny<Portfolio>()), Times.Never);
            }
        }

        [Test]
        public async Task An_upper_unit_is_saved_with_the_structure_unchanged()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(TwoLevels());
            structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureForChange(TwoLevels(), Guid.NewGuid()));
            structureStore.Setup(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var outcome = await Subject().CreateUpperUnit(LevelId.Portfolio, new Portfolio { Name = "Checkout Revamp" }, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.InstanceOf<UnitSaveOutcome.UnitSaved>());
                structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task A_level_removed_between_the_check_and_the_save_is_not_found_and_nothing_is_committed()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(TwoLevels());
            structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>())).ReturnsAsync(new StructureForChange(OnlyTheLeafLevel(), Guid.NewGuid()));

            var outcome = await Subject().CreateUpperUnit(LevelId.Portfolio, new Portfolio { Name = "Checkout Revamp" }, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.LevelNotFound(LevelId.Portfolio)));
                structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Never);
            }
        }

        [Test]
        public async Task A_create_that_loses_every_compare_and_set_gives_up_after_three_attempts()
        {
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(TwoLevels());
            structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>())).ReturnsAsync(() => new StructureForChange(TwoLevels(), Guid.NewGuid()));
            structureStore.Setup(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var outcome = await Subject().CreateUpperUnit(LevelId.Portfolio, new Portfolio { Name = "Checkout Revamp" }, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.ChangedMeanwhile()));
                structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
            }
        }

        [Test]
        public async Task Before_the_levels_are_built_a_unit_above_the_second_level_is_not_found_and_not_saved()
        {
            var outcome = await Subject().CreateUpperUnit(new LevelId(3), new Portfolio { Name = "Checkout Revamp" }, CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.LevelNotFound(new LevelId(3))));
                unitStore.Verify(store => store.SaveChanges(), Times.Never);
            }
        }

        private static OrganisationStructure TwoLevels()
            => OrganisationStructure.Seed(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Programme", "Programmes"), new TermPair("Outcome", "Outcomes"));

        private static OrganisationStructure OnlyTheLeafLevel()
        {
            var structure = TwoLevels();
            structure.RemoveLevelAbove(unitsOnIt: 0);
            return structure;
        }

        private UnitLifecycleService Subject()
            => new(Mock.Of<IUnitReader>(), unitStore.Object, Mock.Of<IFeatureWorkReader>(), Mock.Of<IUpdateQueueService>(), Mock.Of<IDomainEventDispatcher>(),
                Mock.Of<IUnitItemTypes>(), structureStore.Object);
    }
}
