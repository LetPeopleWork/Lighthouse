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
    /// Which type line a dismissal stores, and that before the levels are built there is no line to dismiss and no level
    /// to rename, so nothing is stored.
    /// </summary>
    [TestFixture]
    public class LevelAdministrationServiceTest
    {
        private static LevelTerminologyRows NoRows() => new(Mock.Of<ITerminologyStore>());

        [Test]
        public async Task Before_the_first_upgrade_a_dismissal_finds_no_line_and_stores_nothing()
        {
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);
            var mappingStore = new Mock<IConnectionMappingStore>();
            var dismissalStore = new Mock<IUpgradeNoteDismissalStore>();

            var outcome = await new LevelAdministrationService(structureStore.Object, mappingStore.Object, dismissalStore.Object, Mock.Of<IDomainEventDispatcher>(), Mock.Of<ILevelUnitCount>(), NoRows(), new LevelAddBack(structureStore.Object, NoRows()), new ConnectionMappingSweep(Mock.Of<IConnectionMappingStore>(), structureStore.Object, Mock.Of<IConnectionReader>()))
                .DismissTypeOnBothLevels(4, "Epic");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NotFound>());
                mappingStore.VerifyNoOtherCalls();
                dismissalStore.VerifyNoOtherCalls();
            }
        }

        private static ConnectionMapping OnBothLevels(int connectionId, string type)
            => ConnectionMapping.From(connectionId, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story", type], [LevelId.Portfolio] = [type] });

        private static async Task<LevelWriteOutcome> Dismiss(Mock<IUpgradeNoteDismissalStore> dismissalStore, int connectionId, string type)
        {
            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync(
                OrganisationStructure.Seed(new TermPair("Team", "Teams"), new TermPair("Work Item", "Work Items"), new TermPair("Portfolio", "Portfolios"), new TermPair("Feature", "Features")));
            var mappingStore = new Mock<IConnectionMappingStore>();
            mappingStore.Setup(store => store.All(It.IsAny<CancellationToken>())).ReturnsAsync([OnBothLevels(4, "Epic"), OnBothLevels(5, "Initiative")]);

            return await new LevelAdministrationService(structureStore.Object, mappingStore.Object, dismissalStore.Object, Mock.Of<IDomainEventDispatcher>(), Mock.Of<ILevelUnitCount>(), NoRows(), new LevelAddBack(structureStore.Object, NoRows()), new ConnectionMappingSweep(Mock.Of<IConnectionMappingStore>(), structureStore.Object, Mock.Of<IConnectionReader>()))
                .DismissTypeOnBothLevels(connectionId, type);
        }

        [Test]
        public async Task A_dismissal_stores_the_line_of_that_connection_in_the_spelling_it_is_shown_in()
        {
            var dismissalStore = new Mock<IUpgradeNoteDismissalStore>();

            var outcome = await Dismiss(dismissalStore, 4, "epic");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.Done>());
                dismissalStore.Verify(store => store.Dismiss(4, "Epic", It.IsAny<CancellationToken>()), Times.Once);
                dismissalStore.VerifyNoOtherCalls();
            }
        }

        [Test]
        public async Task A_type_only_another_connection_has_on_both_levels_is_no_line_to_dismiss_and_nothing_is_stored()
        {
            var dismissalStore = new Mock<IUpgradeNoteDismissalStore>();

            var outcome = await Dismiss(dismissalStore, 4, "Initiative");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NotFound>());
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
                    structureStore.Object, Mock.Of<IConnectionMappingStore>(), Mock.Of<IUpgradeNoteDismissalStore>(), domainEvents.Object, Mock.Of<ILevelUnitCount>(), NoRows(), new LevelAddBack(structureStore.Object, NoRows()), new ConnectionMappingSweep(Mock.Of<IConnectionMappingStore>(), structureStore.Object, Mock.Of<IConnectionReader>()))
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
