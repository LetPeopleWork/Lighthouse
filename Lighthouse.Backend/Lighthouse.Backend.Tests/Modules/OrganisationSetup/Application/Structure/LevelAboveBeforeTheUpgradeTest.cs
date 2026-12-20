using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>
    /// Removing or adding back the level above before the start-up step has built the levels finds no level, and
    /// changes nothing; and a level above cannot be added back while its Terminology rows are missing.
    /// </summary>
    [TestFixture]
    public class LevelAboveBeforeTheUpgradeTest
    {
        private Mock<IOrganisationStructureStore> structureStore = null!;

        private Mock<ITerminologyStore> terminologyRows = null!;

        [SetUp]
        public void SetUp()
        {
            structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>())).ReturnsAsync((StructureForChange?)null);
            terminologyRows = new Mock<ITerminologyStore>();
        }

        [Test]
        public async Task Removing_the_level_above_before_the_levels_are_built_finds_no_level_and_saves_nothing()
        {
            var outcome = await Administration().RemoveLevelAbove();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NotFound>());
            structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task Adding_the_level_above_before_the_levels_are_built_finds_no_level_and_saves_nothing()
        {
            var outcome = await Administration().AddLevelAbove();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.InstanceOf<LevelWriteOutcome.NotFound>());
            structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public void The_level_above_cannot_take_its_seeded_words_while_rows_are_missing_and_the_refusal_names_them()
        {
            TerminologyEntry[] onlyTwo = [new() { Key = "portfolio", DefaultValue = "Portfolio" }, new() { Key = "feature", DefaultValue = "Feature" }];

            var refusal = Assert.Throws<InvalidOperationException>(() => TerminologyWords.SeededLevelAbove(onlyTwo));

            Assert.That(refusal.Message, Is.EqualTo(
                "The Terminology rows [portfolios, features] are missing, so the level above cannot be added with its seeded words. "
                + "They are written by the Terminology seeder; start the application again so it seeds them, then add the level again."));
        }

        private LevelAdministrationService Administration()
        {
            var rows = new LevelTerminologyRows(terminologyRows.Object);
            return new LevelAdministrationService(
                structureStore.Object,
                Mock.Of<IConnectionMappingStore>(),
                Mock.Of<IUpgradeNoteDismissalStore>(),
                Mock.Of<IDomainEventDispatcher>(),
                Mock.Of<ILevelUnitCount>(),
                rows,
                new LevelAddBack(structureStore.Object, rows),
                new ConnectionMappingSweep(Mock.Of<IConnectionMappingStore>(), structureStore.Object, Mock.Of<IConnectionReader>()));
        }
    }
}
