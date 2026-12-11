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

            Assert.That(Deliveries(scope).GetById(id)!.Features.Select(feature => feature.Id), Is.EqualTo(new[] { Checkout }));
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

        private async Task<int> AStoredDeliveryHoldingCheckout(string name)
        {
            using var scope = harness.NewScope();
            var repository = Deliveries(scope);
            var delivery = new Delivery(name, TestToday.FrozenNow.UtcDateTime.AddDays(30), Payments);
            delivery.ReplaceFeatures(repository.GetFeaturesByIds([Checkout]));
            repository.Add(delivery);
            await repository.Save();

            return delivery.Id;
        }

        private static IDeliveryRepository Deliveries(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
    }
}
