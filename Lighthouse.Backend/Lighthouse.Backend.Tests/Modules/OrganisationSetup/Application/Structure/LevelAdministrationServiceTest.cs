using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>The dismissal of a type line before the levels are built: there is no line yet, so nothing is stored.</summary>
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

            var outcome = await new LevelAdministrationService(structureStore.Object, mappingStore.Object, dismissalStore.Object)
                .DismissTypeOnBothLevels(4, "Epic");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NotFound>());
                mappingStore.VerifyNoOtherCalls();
                dismissalStore.VerifyNoOtherCalls();
            }
        }
    }
}
