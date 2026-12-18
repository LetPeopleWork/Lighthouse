using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestDoubles;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// The remaining work of an upper unit is worked out only while its level sits right above the leaf units. Once a
    /// level is added below it, a refresh leaves its items with no work of any leaf unit instead.
    /// </summary>
    [TestFixture]
    public class RemainingWorkRefreshOffTheSecondPlaceTest
    {
        private readonly Portfolio initiatives = new() { Id = 7, Name = "Initiatives" };

        private Mock<IFeatureRepository> features = null!;

        private Mock<IWorkItemRepository> workItems = null!;

        private Feature item = null!;

        [SetUp]
        public void SetUp()
        {
            item = new Feature(new Team { Id = 1, Name = "Squad" }, 4) { Id = 11, ReferenceId = "I-11", Name = "I-11" };
            features = new Mock<IFeatureRepository>();
            features.Setup(repository => repository.EveryFeatureOfPortfolio(7)).Returns([item]);
            workItems = new Mock<IWorkItemRepository>();
            workItems.Setup(repository => repository.ItemsWithParent(It.IsAny<string>())).Returns([]);
        }

        private static StructureRead.Migrated Levels(params (LevelId Level, int Place)[] levels)
            => new StructureRead.Migrated(new OrganisationStructureView(
                [.. levels.Select(level => new LevelView(level.Level, level.Place, "Unit", "Units", "Item", "Items"))]));

        private async Task IsRefreshed(StructureRead read)
        {
            var structureQuery = new Mock<IOrganisationStructureQuery>();
            structureQuery.Setup(query => query.Structure(It.IsAny<CancellationToken>())).ReturnsAsync(read);
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.AllTeams()).Returns([]);
            var sizing = new DefaultFeatureSize(
                Mock.Of<ILogger<DefaultFeatureSize>>(),
                new FakeLighthouseClock(new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero)),
                new UpdateCancellationContext(),
                new SizeGuessFromTheColumns(_ => initiatives),
                Mock.Of<IUpperUnitMetricsService>());
            var refresh = new RemainingWorkRefresh(Mock.Of<ILogger<RemainingWorkRefresh>>(), features.Object, workItems.Object, units.Object, sizing, structureQuery.Object);

            await refresh.UpdateRemainingWorkOfUpperUnit(initiatives, new Lazy<PortfolioOnItsConnection?>(() => null));
        }

        [Test]
        public async Task An_upper_unit_pushed_off_the_place_right_above_the_leaf_leaves_its_items_with_no_work_and_saves_them()
        {
            await IsRefreshed(Levels((LevelId.Team, 1), (LevelId.FromNumber(3), 2), (LevelId.Portfolio, 3)));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(item.FeatureWork, Is.Empty);
                features.Verify(repository => repository.Save(), Times.Once);
                workItems.Verify(repository => repository.ItemsWithParent(It.IsAny<string>()), Times.Never);
            }
        }

        [Test]
        public async Task An_upper_unit_right_above_the_leaf_has_its_remaining_work_worked_out()
        {
            await IsRefreshed(Levels((LevelId.Team, 1), (LevelId.Portfolio, 2), (LevelId.FromNumber(3), 3)));

            workItems.Verify(repository => repository.ItemsWithParent("I-11"), Times.AtLeastOnce);
        }

        [Test]
        public async Task An_upper_unit_whose_level_the_structure_does_not_list_is_treated_as_right_above_the_leaf()
        {
            await IsRefreshed(Levels((LevelId.Team, 1), (LevelId.FromNumber(3), 2)));

            workItems.Verify(repository => repository.ItemsWithParent("I-11"), Times.AtLeastOnce);
        }

        [Test]
        public async Task Before_the_levels_are_built_every_upper_unit_is_treated_as_right_above_the_leaf()
        {
            await IsRefreshed(new StructureRead.NotMigrated());

            workItems.Verify(repository => repository.ItemsWithParent("I-11"), Times.AtLeastOnce);
        }
    }
}
