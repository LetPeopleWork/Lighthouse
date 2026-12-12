using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Units;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Units
{
    /// <summary>
    /// Before the start-up step has built the levels there is no structure to check a new Portfolio against, so it is
    /// saved as it was before the levels existed.
    /// </summary>
    [TestFixture]
    public class PortfolioCreateBeforeTheUpgradeTest
    {
        [Test]
        public async Task A_Portfolio_created_before_the_levels_are_built_is_saved_once_without_a_structure_check()
        {
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>())).ReturnsAsync((StructureForChange?)null);
            var unitStore = new Mock<IUnitStore>();
            var subject = new UnitLifecycleService(
                Mock.Of<IUnitReader>(), unitStore.Object, Mock.Of<IFeatureWorkReader>(), Mock.Of<IUpdateQueueService>(),
                Mock.Of<IDomainEventDispatcher>(), Mock.Of<IUnitItemTypes>(), structureStore.Object);

            var outcome = await subject.CreatePortfolio(new Portfolio { Id = 7, Name = "Checkout Revamp" }, CancellationToken.None);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.EqualTo(new UnitSaveOutcome.UnitSaved(UnitId.ForPortfolio(7))));
            unitStore.Verify(store => store.SaveChanges(), Times.Once);
            structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}
