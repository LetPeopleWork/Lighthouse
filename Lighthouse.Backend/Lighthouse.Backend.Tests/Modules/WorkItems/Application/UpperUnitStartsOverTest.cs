using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>An upper unit whose item settings changed starts over: it claims nothing and tells that each item it held left it.</summary>
    [TestFixture]
    public class UpperUnitStartsOverTest
    {
        [Test]
        public async Task An_upper_unit_that_starts_over_lets_go_of_every_item_and_publishes_that_each_left()
        {
            var upperUnit = new Portfolio { Id = 7, Name = "Release 1" };
            var item = new Feature { Id = 1, ReferenceId = "F-1", Name = "F-1", Order = "1" };
            item.IsHeldBy(upperUnit);
            var features = new Mock<IFeatureRepository>();
            features.Setup(repository => repository.EveryFeatureClaimedBy(7)).Returns([item]);
            features.Setup(repository => repository.EveryFeatureOfPortfolio(7)).Returns([item]);
            var holders = new Mock<IItemHolders>();
            holders.Setup(store => store.Release(1, 7, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            var dispatcher = new Mock<IDomainEventDispatcher>();
            var subject = new UpperUnitStartsOver(
                new UpperUnitHolding(features.Object, FeatureOrderingTestHelper.FollowingTheTracker(), holders.Object),
                new FeatureBlockedEvents(Mock.Of<IBlockedItemService>(), Mock.Of<IFeatureBlockedTransitionRepository>(), dispatcher.Object));

            await subject.LetGoOfEveryItem(upperUnit);

            Assert.That(item.Portfolios, Does.Not.Contain(upperUnit));
            dispatcher.Verify(d => d.PublishAsync(new ItemLeftUpperUnit(1, UnitId.ForPortfolio(7)), It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
