using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Repository
{
    [TestFixture]
    public class DeliveryRepositoryTest
    {
        private const int Payments = 1;

        private const int Checkout = 7;

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task StoreAPortfolioWithAFeature()
        {
            harness = UnitPorts.NewHarness(services => services.AddScoped<IDeliveryRepository, DeliveryRepository>());

            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context => context.Portfolios.Add(UnitPorts.APortfolio(Payments, "Payments", connection)));
            await UnitPorts.Stored(harness, context => context.Features.Add(UnitPorts.AFeature(Checkout, "Checkout")));
        }

        [TearDown]
        public void RemoveTheDatabase() => harness.Dispose();

        [Test]
        public void GetById_WithInvalidId_ReturnsNull()
        {
            using var scope = harness.NewScope();

            Assert.That(Deliveries(scope).GetById(999), Is.Null);
        }

        [Test]
        public async Task GetById_WithValidId_ReturnsDeliveryWithItsFeatures()
        {
            var id = await AStoredDeliveryHoldingCheckout("Spring Launch");

            using var scope = harness.NewScope();

            Assert.That(Deliveries(scope).GetById(id)!.FeatureIds, Is.EqualTo(new[] { Checkout }));
        }

        [Test]
        public async Task Remove_DeliveryHoldingAFeature_RemovesOnlyThatDelivery()
        {
            var removed = await AStoredDeliveryHoldingCheckout("Spring Launch");
            var kept = await AStoredDeliveryHoldingCheckout("Summer Launch");

            using (var scope = harness.NewScope())
            {
                var repository = Deliveries(scope);
                repository.Remove(removed);
                await repository.Save();
            }

            using var afterwards = harness.NewScope();

            Assert.That(Deliveries(afterwards).GetByPortfolioAsync(Payments).Select(delivery => delivery.Id), Is.EqualTo(new[] { kept }));
        }

        [Test]
        public async Task GetRecordableByPortfolio_ArchivedDelivery_LeavesItOutWhileThePlainReadKeepsIt()
        {
            var archived = await AStoredDeliveryHoldingCheckout("Spring Launch");
            using (var scope = harness.NewScope())
            {
                var repository = Deliveries(scope);
                repository.GetByIdForUpdate(archived)!.Archive(TestToday.FrozenNow.UtcDateTime);
                await repository.Save();
            }

            using var afterwards = harness.NewScope();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Deliveries(afterwards).GetRecordableByPortfolio(Payments), Is.Empty);
                Assert.That(Deliveries(afterwards).GetByPortfolioAsync(Payments).Select(delivery => delivery.Id), Is.EqualTo(new[] { archived }),
                    "The Portfolio screen still has to be able to list an archived Delivery, so the plain read must keep returning it.");
            }
        }

        [Test]
        public void RecordableDeliveries_ArchivedDelivery_CannotBeAmongThem()
        {
            var archived = new Delivery("Spring Launch", TestToday.FrozenNow.UtcDateTime.AddDays(30), Payments) { Id = 7 };
            archived.Archive(TestToday.FrozenNow.UtcDateTime);

            Assert.Throws<ArgumentException>(() => new RecordableDeliveries([archived]));
        }

        [Test]
        public async Task RemoveItemFromActiveDeliveriesOf_TakesTheItemOutOfThatUpperUnitsActiveDeliveriesOnly()
        {
            const int billing = 2;
            const int refunds = 8;
            await UnitPorts.Stored(harness, context => context.Portfolios.Add(UnitPorts.APortfolio(billing, "Billing", context.WorkTrackingSystemConnections.First().Id)));
            await UnitPorts.Stored(harness, context => context.Features.Add(UnitPorts.AFeature(refunds, "Refunds")));
            var active = await AStoredDelivery("Spring Launch", Payments, Checkout, refunds);
            var archived = await AStoredDelivery("Winter Launch", Payments, Checkout);
            var anotherUnits = await AStoredDelivery("Autumn Launch", billing, Checkout);
            using (var scope = harness.NewScope())
            {
                var repository = Deliveries(scope);
                repository.GetByIdForUpdate(archived)!.Archive(TestToday.FrozenNow.UtcDateTime);
                await repository.Save();
            }

            int removed;
            using (var scope = harness.NewScope())
            {
                removed = await Deliveries(scope).RemoveItemFromActiveDeliveriesOf(Checkout, Payments, CancellationToken.None);
            }

            using var afterwards = harness.NewScope();
            using (Assert.EnterMultipleScope())
            {
                Assert.That(removed, Is.EqualTo(1));
                Assert.That(Deliveries(afterwards).GetById(active)!.FeatureIds, Is.EqualTo(new[] { refunds }), "Only the item that left goes, the rest of the Delivery stays.");
                Assert.That(Deliveries(afterwards).GetById(archived)!.FeatureIds, Is.EqualTo(new[] { Checkout }), "An archived Delivery keeps what it held when it was closed.");
                Assert.That(Deliveries(afterwards).GetById(anotherUnits)!.FeatureIds, Is.EqualTo(new[] { Checkout }), "Another upper unit's Delivery keeps the item.");
            }
        }

        private async Task<int> AStoredDelivery(string name, int upperUnitId, params int[] itemIds)
        {
            using var scope = harness.NewScope();
            var repository = Deliveries(scope);
            var delivery = new Delivery(name, TestToday.FrozenNow.UtcDateTime.AddDays(30), upperUnitId);
            delivery.ReplaceFeatures(itemIds);
            repository.Add(delivery);
            await repository.Save();

            return delivery.Id;
        }

        private Task<int> AStoredDeliveryHoldingCheckout(string name) => AStoredDelivery(name, Payments, Checkout);

        private static IDeliveryRepository Deliveries(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
    }
}
