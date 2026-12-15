using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Adapters.Persistence
{
    /// <summary>The level above an upper unit is asked of the structure, and every case of the answer is named.</summary>
    [TestFixture]
    public class UnitReaderLevelAboveTest
    {
        private static readonly LevelId Programs = LevelId.FromNumber(3);

        private static readonly LevelId ValueStreams = LevelId.FromNumber(4);

        private readonly Mock<PortfolioRepository> portfolios = UnitRepositoryDoubles.Portfolios();

        private readonly Mock<IOrganisationStructureQuery> structure = new();

        [SetUp]
        public void AStructureOfInitiativesProgramsAndValueStreams()
        {
            var built = new StructureRead.Migrated(new OrganisationStructureView(
            [
                new LevelView(LevelId.Team, 1, "Team", "Teams", "Work Item", "Work Items"),
                new LevelView(LevelId.Portfolio, 2, "Initiative", "Initiatives", "Epic", "Epics"),
                new LevelView(Programs, 3, "Program", "Programs", "Change", "Changes"),
                new LevelView(ValueStreams, 4, "Value Stream", "Value Streams", "Capability", "Capabilities"),
            ]));
            structure.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(built);
            portfolios.Setup(repository => repository.GetById(7)).Returns(AnUnitOn(LevelId.Portfolio));
            portfolios.Setup(repository => repository.GetById(8)).Returns(AnUnitOn(ValueStreams));
        }

        [Test]
        public async Task A_unit_below_the_top_is_told_the_level_right_above_it_by_place_not_by_number()
        {
            var outcome = await Reader().LevelAboveUnit(7, CancellationToken.None);

            Assert.That(outcome, Is.EqualTo(new LevelAboveUnit.Level(Programs)));
        }

        [Test]
        public async Task The_unit_on_the_top_level_has_no_level_above()
        {
            var outcome = await Reader().LevelAboveUnit(8, CancellationToken.None);

            Assert.That(outcome, Is.EqualTo(new LevelAboveUnit.NoLevelAbove()));
        }

        [Test]
        public async Task A_unit_nobody_holds_is_named_as_not_found_and_never_as_having_no_level_above()
        {
            var outcome = await Reader().LevelAboveUnit(99, CancellationToken.None);

            Assert.That(outcome, Is.EqualTo(new LevelAboveUnit.UnitNotFound()));
        }

        [Test]
        public void A_reader_built_without_the_structure_refuses_loudly()
        {
            Assert.That(
                () => new UnitReader(UnitRepositoryDoubles.Teams().Object, portfolios.Object, null!),
                Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("structureQuery"));
        }

        private UnitReader Reader() => new(UnitRepositoryDoubles.Teams().Object, portfolios.Object, structure.Object);

        private static Portfolio AnUnitOn(LevelId level)
        {
            var unit = new Portfolio { Name = "Unit" };
            unit.PlaceOnUpperLevel(level);
            return unit;
        }
    }
}
