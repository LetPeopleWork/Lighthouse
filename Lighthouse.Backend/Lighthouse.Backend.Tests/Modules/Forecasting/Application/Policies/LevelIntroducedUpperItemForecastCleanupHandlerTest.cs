using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Application.Policies;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Application.Policies
{
    /// <summary>
    /// Once a level is added, the items of every upper unit that is no longer right above the leaf units lose their
    /// completion rows, each item once even when two upper units hold it; the items still on that place keep theirs.
    /// </summary>
    [TestFixture]
    public class LevelIntroducedUpperItemForecastCleanupHandlerTest
    {
        private static readonly int[] EachItemOnce = [11, 12];

        private Mock<IItemForecastStore> forecasts = null!;

        private IReadOnlyCollection<int>? dropped;

        [SetUp]
        public void SetUp()
        {
            dropped = null;
            forecasts = new Mock<IItemForecastStore>();
            forecasts.Setup(store => store.DropCompletionRowsOf(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
                .Callback((IReadOnlyCollection<int> itemIds, CancellationToken _) => dropped = itemIds)
                .Returns(Task.CompletedTask);
        }

        private LevelIntroducedUpperItemForecastCleanupHandler Handler()
        {
            var squad = new Team { Id = 1, Name = "Squad" };
            var shared = new Feature(squad, 2) { Id = 11, ReferenceId = "I-11", Name = "I-11" };
            var units = new Mock<IUnitReader>();
            units.Setup(reader => reader.AllPortfolios()).Returns([new Portfolio { Id = 7, Name = "North" }, new Portfolio { Id = 8, Name = "South" }]);
            var features = new Mock<IFeatureRepository>();
            features.Setup(repository => repository.EveryFeatureOfPortfolio(7)).Returns([shared, new Feature(squad, 1) { Id = 12, ReferenceId = "I-12", Name = "I-12" }]);
            features.Setup(repository => repository.EveryFeatureOfPortfolio(8)).Returns([shared]);
            return new LevelIntroducedUpperItemForecastCleanupHandler(units.Object, features.Object, forecasts.Object);
        }

        [Test]
        public async Task The_items_of_upper_units_pushed_off_the_place_right_above_the_leaf_lose_their_completion_rows_once_each()
        {
            await Handler().HandleAsync(new LevelIntroduced(LevelId.FromNumber(3), LevelId.FromNumber(3)), CancellationToken.None);

            Assert.That(dropped, Is.EqualTo(EachItemOnce));
        }

        [Test]
        public async Task The_items_of_upper_units_still_right_above_the_leaf_keep_their_completion_rows()
        {
            await Handler().HandleAsync(new LevelIntroduced(LevelId.FromNumber(3), LevelId.Portfolio), CancellationToken.None);

            Assert.That(dropped, Is.Empty);
        }

        [Test]
        public async Task Handling_no_event_is_a_programming_error()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Handler().HandleAsync(null!, CancellationToken.None));
        }
    }
}
