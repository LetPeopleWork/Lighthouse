using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application.Policies
{
    /// <summary>
    /// Once a level is added, only the items of the upper units right above the leaf units keep the work of each leaf
    /// unit; the items of an upper unit pushed off that place lose it in one save.
    /// </summary>
    [TestFixture]
    public class LevelIntroducedUpperItemWorkCleanupHandlerTest
    {
        private Mock<IFeatureRepository> features = null!;

        private Feature item = null!;

        [SetUp]
        public void SetUp()
        {
            var squad = new Team { Id = 1, Name = "Squad" };
            item = new Feature(squad, 4) { Id = 11, ReferenceId = "I-11", Name = "I-11" };
            features = new Mock<IFeatureRepository>();
            features.Setup(repository => repository.EveryFeatureOfPortfolio(7)).Returns([item]);
        }

        private LevelIntroducedUpperItemWorkCleanupHandler Handler()
        {
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.AllPortfolios()).Returns([new Portfolio { Id = 7, Name = "Initiatives" }]);
            return new LevelIntroducedUpperItemWorkCleanupHandler(units.Object, features.Object);
        }

        [Test]
        public async Task The_items_of_upper_units_pushed_off_the_place_right_above_the_leaf_lose_the_work_of_every_leaf_unit()
        {
            await Handler().HandleAsync(new LevelIntroduced(LevelId.FromNumber(3), LevelId.FromNumber(3)), CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(item.FeatureWork, Is.Empty);
                features.Verify(repository => repository.Save(), Times.Once);
            }
        }

        [Test]
        public async Task The_items_of_upper_units_still_right_above_the_leaf_keep_their_work()
        {
            await Handler().HandleAsync(new LevelIntroduced(LevelId.FromNumber(3), LevelId.Portfolio), CancellationToken.None);

            Assert.That(item.FeatureWork.Sum(work => work.RemainingWorkItems), Is.EqualTo(4));
        }

        [Test]
        public async Task Handling_no_event_is_a_programming_error()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Handler().HandleAsync(null!, CancellationToken.None));
        }
    }
}
