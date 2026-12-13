using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Promises.Application.Policies;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.Promises.Application.Policies
{
    /// <summary>An item that left an upper unit leaves that unit's active Deliveries, and the log says so only when it was in one.</summary>
    [TestFixture]
    public class ItemLeftUpperUnitDeliveryHandlerTest
    {
        [TestCase(2, 1)]
        [TestCase(1, 1)]
        [TestCase(0, 0)]
        public async Task The_item_leaves_the_units_active_Deliveries_and_the_log_tells_only_when_it_was_in_one(int deliveriesLeft, int linesLogged)
        {
            var deliveries = new Mock<IDeliveryRepository>();
            deliveries.Setup(repository => repository.RemoveItemFromActiveDeliveriesOf(11, 7, It.IsAny<CancellationToken>())).ReturnsAsync(deliveriesLeft);
            var logger = new RecordingLogger<ItemLeftUpperUnitDeliveryHandler>();

            await new ItemLeftUpperUnitDeliveryHandler(deliveries.Object, logger).HandleAsync(new ItemLeftUpperUnit(11, UnitId.ForPortfolio(7)), CancellationToken.None);

            deliveries.Verify(repository => repository.RemoveItemFromActiveDeliveriesOf(11, 7, It.IsAny<CancellationToken>()), Times.Once);
            Assert.That(logger.Written(LogLevel.Information), Has.Count.EqualTo(linesLogged));
            if (linesLogged > 0)
            {
                Assert.That(logger.Written(LogLevel.Information)[0], Does.Contain($"left {deliveriesLeft} active Deliveries"));
            }
        }
    }
}
