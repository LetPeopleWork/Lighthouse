using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Mapping;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application.Mapping
{
    /// <summary>
    /// What a mapping read and a removal do before the upgrade has built the levels: the read lists the Team and the
    /// Portfolio level and flags a type both list, and a removal from the Portfolio level narrows the Portfolios, in
    /// number order, and asks for their data again only when one of them changed.
    /// </summary>
    [TestFixture]
    public class ConnectionMappingAdministrationServiceTest
    {
        private const int ConnectionId = 7;

        private const string Version = "read-version";

        private static readonly string[] JustEpic = ["Epic"];

        private static readonly int[] ThreeThenTwelve = [3, 12];

        private Mock<IConnectionMappingStore> mappingStore = null!;

        private Mock<IUnitReader> unitReader = null!;

        private Mock<IDomainEventDispatcher> dispatcher = null!;

        private ConnectionMappingAdministrationService service = null!;

        [SetUp]
        public void SetUp()
        {
            mappingStore = new Mock<IConnectionMappingStore>();
            mappingStore.Setup(store => store.LoadForChange(ConnectionId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MappingForChange(
                    ConnectionMapping.From(ConnectionId, new Dictionary<LevelId, IReadOnlyList<string>> { [LevelId.Team] = ["Story", "Epic"], [LevelId.Portfolio] = ["Epic", "Initiative"] }),
                    Version));
            mappingStore.Setup(store => store.InOneTransaction(It.IsAny<Func<CancellationToken, Task<bool>>>(), It.IsAny<CancellationToken>()))
                .Returns((Func<CancellationToken, Task<bool>> work, CancellationToken cancellationToken) => work(cancellationToken));
            mappingStore.Setup(store => store.TakeIfUnchanged(ConnectionId, It.IsAny<IReadOnlyCollection<LevelId>>(), Version, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var connections = new Mock<IRepository<WorkTrackingSystemConnection>>();
            connections.Setup(repository => repository.GetById(ConnectionId))
                .Returns(new WorkTrackingSystemConnection { Id = ConnectionId, Name = "Jira", WorkTrackingSystem = WorkTrackingSystems.Jira });

            var structureStore = new Mock<IOrganisationStructureStore>();
            structureStore.Setup(store => store.Load(It.IsAny<CancellationToken>())).ReturnsAsync((OrganisationStructure?)null);

            unitReader = new Mock<IUnitReader>();
            unitReader.Setup(reader => reader.TeamCountsByConnection()).Returns(new Dictionary<int, int> { [ConnectionId] = 2 });
            unitReader.Setup(reader => reader.PortfolioCountsByConnection()).Returns(new Dictionary<int, int> { [ConnectionId] = 1 });
            unitReader.Setup(reader => reader.TeamsStoredOnConnection(ConnectionId)).Returns([]);

            dispatcher = new Mock<IDomainEventDispatcher>();
            service = new ConnectionMappingAdministrationService(
                mappingStore.Object, connections.Object, structureStore.Object, unitReader.Object, Mock.Of<IUnitStore>(), dispatcher.Object);
        }

        [Test]
        public async Task Before_the_upgrade_the_read_lists_the_Team_and_the_Portfolio_level_and_flags_a_type_on_both()
        {
            var read = await service.Read(ConnectionId);

            var mapping = ((MappingRead.Found)read).Mapping;
            Assert.That(mapping.Levels, Is.EqualTo(new[]
            {
                new MappedLevel("Team", 2, [new MappedType("Story", false), new MappedType("Epic", true)]),
                new MappedLevel("Portfolio", 1, [new MappedType("Epic", true), new MappedType("Initiative", false)]),
            }).Using<MappedLevel>((left, right) => left.Level == right.Level && left.UnitCount == right.UnitCount && left.Types.SequenceEqual(right.Types)),
                "WHAT: the read before the upgrade did not list Team then Portfolio with Epic flagged on both. WHY: until the levels are built the two levels of today are the "
                + "ones a mapping lists. HOW: read the Team and the Portfolio level when no structure is stored.");
        }

        [Test]
        public async Task Removing_a_type_from_the_Portfolio_level_narrows_the_Portfolios_in_number_order_and_asks_for_their_data_again()
        {
            var later = APortfolio(12, "Initiative", "Epic");
            var earlier = APortfolio(3, "Initiative");
            GivenThePortfolios(later, earlier);
            var trackedLater = APortfolio(12, "Initiative", "Epic");
            var trackedEarlier = APortfolio(3, "Initiative");
            unitReader.Setup(reader => reader.FindPortfolio(12)).Returns(trackedLater);
            unitReader.Setup(reader => reader.FindPortfolio(3)).Returns(trackedEarlier);

            var readers = await service.ReadersOf(ConnectionId, "Portfolio", "Initiative");
            var outcome = await service.Remove(ConnectionId, "Portfolio", "Initiative", Version, [UnitId.ForPortfolio(3), UnitId.ForPortfolio(12)]);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(((ReadersRead.Found)readers).Units, Is.EqualTo(new[] { new UnitReading(UnitId.ForPortfolio(3), "Portfolio 3"), new UnitReading(UnitId.ForPortfolio(12), "Portfolio 12") }),
                "WHAT: the Portfolios shown as reading Initiative were not 3 then 12. WHY: the admin confirms the units in a stable order. HOW: list the Portfolios by number.");
            Assert.That(outcome, Is.TypeOf<MappingWriteOutcome.Done>());
            Assert.That(trackedEarlier.WorkItemTypes, Is.Empty, "WHAT: Portfolio 3 still reads Initiative. WHY: a Portfolio level removal narrows the Portfolios. HOW: find the unit as a Portfolio.");
            Assert.That(trackedEarlier.NeedsItemTypes, Is.True, "WHAT: Portfolio 3, left with no type on Jira, is not marked as needing one. HOW: mark a narrowed unit left with none.");
            Assert.That(trackedLater.WorkItemTypes, Is.EqualTo(JustEpic), "WHAT: Portfolio 12 does not read Epic alone. HOW: keep the types the level still lists.");
            unitReader.Verify(reader => reader.FindTeam(It.IsAny<int>()), Times.Never);
            dispatcher.Verify(each => each.PublishAsync(
                It.Is<ConnectionFetchShapeChanged>(changed => changed.ConnectionId == ConnectionId && changed.TeamIds.Count == 0 && changed.PortfolioIds.SequenceEqual(ThreeThenTwelve)),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Test]
        public async Task A_removal_that_narrows_no_unit_asks_for_no_data_again()
        {
            GivenThePortfolios(APortfolio(3, "Epic"));

            var outcome = await service.Remove(ConnectionId, "Portfolio", "Initiative", Version, []);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(outcome, Is.TypeOf<MappingWriteOutcome.Done>());
            dispatcher.Verify(each => each.PublishAsync(It.IsAny<ConnectionFetchShapeChanged>(), It.IsAny<CancellationToken>()), Times.Never,
                "WHAT: a removal no unit read asked for data again. WHY: the fetch of no unit changed, so a refresh would be wasted. HOW: publish only when a unit was rewritten.");
        }

        private void GivenThePortfolios(params Portfolio[] portfolios)
            => unitReader.Setup(reader => reader.PortfoliosStoredOnConnection(ConnectionId)).Returns(portfolios);

        private static Portfolio APortfolio(int id, params string[] types) => new() { Id = id, Name = $"Portfolio {id}", WorkItemTypes = [.. types] };
    }
}
