using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.WorkItems.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Domain;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Application
{
    /// <summary>
    /// An upper unit's refresh claims what its query returns, lets go of what it held and no longer claims, and holds
    /// afterwards only what it could take.
    /// </summary>
    [TestFixture]
    public class UpperUnitHoldingTest
    {
        private Portfolio upperUnit = null!;
        private Mock<IFeatureRepository> features = null!;
        private Mock<IItemHolders> holders = null!;

        [SetUp]
        public void SetUp()
        {
            upperUnit = new Portfolio { Id = 7, Name = "Release 1" };
            features = new Mock<IFeatureRepository>();
            holders = new Mock<IItemHolders>();
        }

        [Test]
        public async Task A_refresh_lets_go_of_what_the_query_dropped_and_holds_only_what_it_could_take()
        {
            var dropped = AnItem(1);
            var droppedButHeldElsewhere = AnItem(2);
            var kept = AnItem(3);
            var heldByAnother = AnItem(4);
            foreach (var claimed in new[] { dropped, droppedButHeldElsewhere, kept })
            {
                claimed.IsHeldBy(upperUnit);
            }

            features.Setup(repository => repository.EveryFeatureOfPortfolio(7)).Returns([dropped, droppedButHeldElsewhere, kept]);
            holders.Setup(store => store.Release(1, 7, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            holders.Setup(store => store.Release(2, 7, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            holders.Setup(store => store.TakeIfUnheld(3, 7, It.IsAny<CancellationToken>())).ReturnsAsync(true);
            holders.Setup(store => store.TakeIfUnheld(4, 7, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            var events = new List<IDomainEvent>();

            var held = await Subject().Settle(upperUnit, new PortfolioFeatures(upperUnit, [dropped, droppedButHeldElsewhere, kept], false), [kept, heldByAnother], events);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(held, Is.EqualTo(new[] { kept }));
                Assert.That(events, Is.EqualTo(new IDomainEvent[] { new ItemLeftUpperUnit(1, UnitId.ForPortfolio(7)) }),
                    "Only an item the unit really let go of has left it.");
                Assert.That(dropped.Portfolios, Does.Not.Contain(upperUnit));
                Assert.That(heldByAnother.Portfolios, Does.Contain(upperUnit), "The unit still claims an item another unit holds.");
            }

            holders.Verify(store => store.Release(3, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never, "An item the query still returns is kept.");
            features.Verify(repository => repository.Save(), Times.Once, "The claims are stored before any holder changes.");
        }

        private UpperUnitHolding Subject() => new(features.Object, FeatureOrderingTestHelper.FollowingTheTracker(), holders.Object);

        private static Feature AnItem(int id) => new() { Id = id, ReferenceId = $"F-{id}", Name = $"F-{id}", Order = id.ToString() };
    }
}
