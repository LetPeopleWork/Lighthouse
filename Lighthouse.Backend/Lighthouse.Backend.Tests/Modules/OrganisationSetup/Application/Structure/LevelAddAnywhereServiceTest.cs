using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Licensing.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Structure
{
    /// <summary>
    /// A named level added through the level service goes on top: it is saved with the Terminology rows of a level that
    /// has them, announced once the save went through, and refused without Premium, without names or when the levels
    /// changed meanwhile, in each case with nothing announced.
    /// </summary>
    [TestFixture]
    public class LevelAddAnywhereServiceTest
    {
        private static readonly string[] OnlyTheItemPlural = ["ItemPlural"];

        private static readonly string[] TheHeldPlacesAndTheNewOne = ["1@1", "5@2", "6@3"];

        private static readonly LevelNames Programs = new("Program", "Programs", "Change", "Changes");

        private readonly List<TerminologyEntry> rows = [];

        private Mock<IOrganisationStructureStore> structureStore = null!;

        private Mock<IDomainEventDispatcher> domainEvents = null!;

        [SetUp]
        public void SetUp()
        {
            rows.Clear();
            foreach (var (key, word) in new[] { ("portfolio", "Portfolio"), ("portfolios", "Portfolios"), ("feature", "Feature"), ("features", "Features") })
            {
                rows.Add(new TerminologyEntry { Key = key, DefaultValue = word, Value = string.Empty, NamesALevel = true });
            }

            structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
            domainEvents = new Mock<IDomainEventDispatcher>();
        }

        private static OrganisationStructure SquadsAndInitiatives()
            => OrganisationStructure.Seed(new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"), new TermPair("Initiative", "Initiatives"), new TermPair("Outcome", "Outcomes"));

        private static OrganisationStructure OnlySquads()
            => new([new Level(LevelId.Team, 1, new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets"))]);

        private void Holding(OrganisationStructure? structure)
            => structureStore.Setup(store => store.LoadForChange(It.IsAny<CancellationToken>()))
                .ReturnsAsync(structure is null ? null : new StructureForChange(structure, Guid.NewGuid()));

        private LevelAdministrationService Service(bool premium)
        {
            var terminologyRows = new LevelTerminologyRows(TheRows());
            var licence = new Mock<ILicenseService>();
            licence.Setup(service => service.CanUsePremiumFeatures()).Returns(premium);
            return new LevelAdministrationService(
                structureStore.Object, Mock.Of<IConnectionMappingStore>(), Mock.Of<IUpgradeNoteDismissalStore>(), domainEvents.Object, Mock.Of<ILevelUnitCount>(),
                terminologyRows, new LevelAddBack(structureStore.Object, terminologyRows, licence.Object), new ConnectionMappingSweep(Mock.Of<IConnectionMappingStore>(), structureStore.Object, Mock.Of<IConnectionReader>()));
        }

        private LevelAdministrationService ServiceWithoutALicence()
        {
            var terminologyRows = new LevelTerminologyRows(TheRows());
            return new LevelAdministrationService(
                structureStore.Object, Mock.Of<IConnectionMappingStore>(), Mock.Of<IUpgradeNoteDismissalStore>(), domainEvents.Object, Mock.Of<ILevelUnitCount>(),
                terminologyRows, new LevelAddBack(structureStore.Object, terminologyRows), new ConnectionMappingSweep(Mock.Of<IConnectionMappingStore>(), structureStore.Object, Mock.Of<IConnectionReader>()));
        }

        private ITerminologyRows TheRows()
        {
            var terminology = new Mock<ITerminologyRows>();
            terminology.Setup(store => store.AllById()).Returns(() => rows);
            terminology.Setup(store => store.FindByKey(It.IsAny<string>())).Returns((string key) => rows.Find(row => row.Key == key));
            return terminology.Object;
        }

        private string RowValues() => string.Join(", ", rows.Select(row => $"{row.Key}={row.Value}"));

        private void NothingWasAnnounced() => Assert.That(domainEvents.Invocations, Is.Empty, "An add that was not saved was announced.");

        private void NothingWasSaved() => structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Never);

        [Test]
        public async Task With_Premium_a_third_level_is_saved_on_top_and_announced_with_the_level_right_above_the_leaf_unchanged()
        {
            Holding(SquadsAndInitiatives());

            var outcome = await Service(premium: true).AddLevelOnTop(Programs);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.Done>());
                structureStore.Verify(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()), Times.Once);
                domainEvents.Verify(events => events.PublishAsync(new LevelIntroduced(LevelId.FromNumber(3), LevelId.Portfolio), It.IsAny<CancellationToken>()), Times.Once);
                Assert.That(RowValues(), Is.EqualTo("portfolio=, portfolios=, feature=, features="), "A level without Terminology rows changed the rows of another level.");
            }
        }

        [Test]
        public async Task A_level_added_as_the_second_level_writes_its_names_into_the_Terminology_rows_of_that_level()
        {
            Holding(OnlySquads());

            var outcome = await Service(premium: true).AddLevelOnTop(Programs);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.Done>());
                Assert.That(RowValues(), Is.EqualTo("portfolio=Program, portfolios=Programs, feature=Change, features=Changes"));
                domainEvents.Verify(events => events.PublishAsync(new LevelIntroduced(LevelId.Portfolio, LevelId.Portfolio), It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task Without_Premium_a_third_level_is_refused_and_nothing_is_saved_or_announced()
        {
            Holding(SquadsAndInitiatives());

            var outcome = await Service(premium: false).AddLevelOnTop(Programs);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NeedsPremium>());
                NothingWasSaved();
                NothingWasAnnounced();
            }
        }

        [Test]
        public async Task Built_without_a_licence_the_service_allows_what_the_free_tier_allows()
        {
            Holding(SquadsAndInitiatives());

            var outcome = await ServiceWithoutALicence().AddLevelOnTop(Programs);

            Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NeedsPremium>());
        }

        [Test]
        public async Task An_add_that_lost_to_another_change_says_so_and_announces_nothing()
        {
            Holding(SquadsAndInitiatives());
            structureStore.Setup(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var outcome = await Service(premium: true).AddLevelOnTop(Programs);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.ChangedMeanwhile>());
                NothingWasAnnounced();
            }
        }

        [Test]
        public async Task An_add_with_a_blank_name_names_it_and_nothing_is_saved()
        {
            Holding(SquadsAndInitiatives());

            var outcome = await Service(premium: true).AddLevelOnTop(Programs with { ItemPlural = " " });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NameMissing>());
                Assert.That((outcome as LevelWriteOutcome.NameMissing)?.Fields, Is.EqualTo(OnlyTheItemPlural));
                NothingWasSaved();
            }
        }

        [Test]
        public async Task Before_the_levels_are_built_an_add_finds_no_level()
        {
            Holding(null);

            var outcome = await Service(premium: true).AddLevelOnTop(Programs);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.NotFound>());
                NothingWasSaved();
            }
        }

        [Test]
        public async Task An_add_without_names_is_a_programming_error()
        {
            Holding(SquadsAndInitiatives());

            await Assert.ThrowsAsync<ArgumentNullException>(() => Service(premium: true).AddLevelOnTop(null!));
        }

        /// <summary>L3: the level saved takes the highest id held plus one on the next place; no held level moves.</summary>
        [Test]
        public async Task A_level_saved_on_top_of_levels_with_a_gap_in_their_ids_keeps_every_held_id_and_place()
        {
            Holding(new OrganisationStructure([new Level(LevelId.Team, 1, new TermPair("Squad", "Squads"), new TermPair("Ticket", "Tickets")), new Level(LevelId.FromNumber(5), 2, new TermPair("Initiative", "Initiatives"), new TermPair("Outcome", "Outcomes"))]));
            StructureForChange? saved = null;
            structureStore.Setup(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>()))
                .Callback((StructureForChange change, CancellationToken _) => saved = change).ReturnsAsync(true);

            var outcome = await Service(premium: true).AddLevelOnTop(Programs);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.Done>());
                Assert.That(saved?.Structure.Levels.Select(level => $"{level.Id.ToNumber()}@{level.Ordinal}"), Is.EqualTo(TheHeldPlacesAndTheNewOne),
                    "The saved levels are not the held ones with the new level appended on the next place.");
            }
        }

        [Test]
        public async Task A_rename_of_the_level_above_the_leaf_writes_the_new_words_into_its_Terminology_rows()
        {
            Holding(SquadsAndInitiatives());

            var outcome = await Service(premium: false).Rename(LevelId.Portfolio, Programs);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.Done>());
                Assert.That(RowValues(), Is.EqualTo("portfolio=Program, portfolios=Programs, feature=Change, features=Changes"));
            }
        }

        [Test]
        public async Task The_add_back_brings_the_level_above_back_in_its_seeded_words_and_resets_its_rows()
        {
            Holding(OnlySquads());
            rows.ForEach(row => row.Value = "Old");

            var outcome = await Service(premium: false).AddLevelAbove();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.Done>());
                Assert.That(RowValues(), Is.EqualTo("portfolio=, portfolios=, feature=, features="));
                NothingWasAnnounced();
            }
        }

        [Test]
        public async Task An_add_back_that_lost_to_another_change_says_so()
        {
            Holding(OnlySquads());
            structureStore.Setup(store => store.SaveIfUnchanged(It.IsAny<StructureForChange>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var outcome = await Service(premium: false).AddLevelAbove();

            Assert.That(outcome, Is.TypeOf<LevelWriteOutcome.ChangedMeanwhile>());
        }
    }
}
