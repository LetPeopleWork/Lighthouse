using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>
    /// Before the levels are built there is no level to rename, so nothing is stored.
    /// </summary>
    [TestFixture]
    public class LevelAdministrationServiceTest
    {
        private static LevelTerminologyRows NoRows() => new(Mock.Of<ITerminologyStore>());

        [Test]
        public async Task Before_the_first_upgrade_a_rename_finds_no_level_and_stores_nothing()
        {
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>())).ReturnsAsync((StructureForChange?)null);
            var domainEvents = new Mock<IDomainEventDispatcher>();

            var outcome = await new LevelAdministrationService(
                    structureStore.Object, domainEvents.Object, Mock.Of<ILevelUnitCount>(), NoRows(), new LevelAddBack(structureStore.Object, NoRows()), new ConnectionMappingSweep(Mock.Of<IConnectionMappingStore>(), structureStore.Object, Mock.Of<IConnectionReader>()), Mock.Of<IConnectionReader>())
                .Rename(LevelId.Team, new LevelNames("Squad", "Squads", "Task", "Tasks"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NotFound>());
                structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Never);
                domainEvents.VerifyNoOtherCalls();
            }
        }
    }
}
