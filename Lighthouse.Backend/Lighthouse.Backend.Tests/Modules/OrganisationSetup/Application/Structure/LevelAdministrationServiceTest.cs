using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>Before the levels are built there is no line to dismiss and no level to rename, so nothing is stored.</summary>
    [TestFixture]
    public class LevelAdministrationServiceTest
    {
        [Test]
        public async Task Before_the_first_upgrade_a_dismissal_finds_no_line_and_stores_nothing()
        {
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);
            var mappingStore = new Mock<IConnectionMappingStore>();
            var dismissalStore = new Mock<IUpgradeNoteDismissalStore>();

            var outcome = await new LevelAdministrationService(structureStore.Object, mappingStore.Object, dismissalStore.Object, Mock.Of<IRepository<TerminologyEntry>>(), Mock.Of<IDomainEventDispatcher>())
                .DismissTypeOnBothLevels(4, "Epic");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NotFound>());
                mappingStore.VerifyNoOtherCalls();
                dismissalStore.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task Before_the_first_upgrade_a_rename_finds_no_level_and_stores_nothing()
        {
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>())).ReturnsAsync((StructureForChange?)null);
            var domainEvents = new Mock<IDomainEventDispatcher>();

            var outcome = await new LevelAdministrationService(
                    structureStore.Object, Mock.Of<IConnectionMappingStore>(), Mock.Of<IUpgradeNoteDismissalStore>(), Mock.Of<IRepository<TerminologyEntry>>(), domainEvents.Object)
                .Rename("Team", new LevelNames("Squad", "Squads", "Task", "Tasks"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NotFound>());
                structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Never);
                domainEvents.VerifyNoOtherCalls();
            }
        }
    }
}
