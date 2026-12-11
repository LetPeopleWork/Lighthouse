using System.Reflection;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.StoredData
{
    /// <summary>
    /// A Delivery knows the Portfolio it belongs to by its id and has no way to load it. It still belongs to that
    /// Portfolio in the database: it is read with the Portfolio's other Deliveries and goes when the Portfolio goes.
    /// Runs on a SQLite database of the test's own, with no web host.
    /// </summary>
    [TestFixture]
    public class DeliveryKnowsItsPortfolioByIdTest
    {
        private const int Payments = 1;

        private const int Logistics = 2;

        private static readonly (string, int) SpringLaunchOfPayments = ("Spring Launch", Payments);

        private static readonly (string, int) SummerLaunchOfPayments = ("Summer Launch", Payments);

        private static readonly (string, int) NewWarehouseOfLogistics = ("New Warehouse", Logistics);

        private static readonly DateTime TheDayTheyAreDue = new(2027, 3, 1, 0, 0, 0, DateTimeKind.Utc);

        private ServicePortHarness harness = null!;

        [SetUp]
        public async Task StoreTwoPortfoliosWithDeliveriesInADatabaseOfTheTestsOwn()
        {
            harness = UnitPorts.NewHarness(services => services.AddScoped<IDeliveryRepository, DeliveryRepository>());

            var connection = await UnitPorts.AConnection(harness);
            await UnitPorts.Stored(harness, context => context.Portfolios.AddRange(
                UnitPorts.APortfolio(Payments, "Payments", connection),
                UnitPorts.APortfolio(Logistics, "Logistics", connection)));
            await UnitPorts.Stored(harness, context => context.Deliveries.AddRange(
                ADelivery(SpringLaunchOfPayments),
                ADelivery(SummerLaunchOfPayments),
                ADelivery(NewWarehouseOfLogistics)));
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public void ADeliveryHoldsTheIdOfItsPortfolioAndCannotLoadThePortfolioItself()
        {
            var waysToThePortfolio = NavigationsFromADeliveryToAPortfolio().Concat(MembersOfADeliveryHoldingAPortfolio()).Distinct();

            Assert.That(waysToThePortfolio, Is.Empty,
                "A Delivery still leads to its Portfolio through the members named here, so loading a Delivery can load a Portfolio that another context owns. "
                + "Remove the members and keep only PortfolioId on the Delivery.");
        }

        [Test]
        public async Task DeletingAPortfolioDeletesItsDeliveriesAndKeepsThoseOfAnotherPortfolio()
        {
            await WhenThePortfolioIsDeleted(Payments);

            Assert.That(AllStoredDeliveries(), Is.EquivalentTo(new[] { NewWarehouseOfLogistics }),
                "After a Portfolio was deleted, the Deliveries left are not exactly those of the other Portfolio. "
                + "A Delivery lives and dies with its Portfolio. Keep PortfolioId a foreign key that cascades.");
        }

        [Test]
        public void ReadingTheDeliveriesOfAPortfolioBringsOnlyItsOwnEachWithThatPortfoliosId()
        {
            Assert.That(DeliveriesReadFor(Payments), Is.EquivalentTo(new[] { SpringLaunchOfPayments, SummerLaunchOfPayments }),
                "Reading one Portfolio's Deliveries does not bring exactly its own with its id. "
                + "Screens and refreshes ask for the Deliveries of one Portfolio. Read them by PortfolioId.");
        }

        [Test]
        public void ReadingOneDeliveryByItsIdSaysWhichPortfolioItBelongsTo()
        {
            Assert.That(DeliveryReadById(IdOf(NewWarehouseOfLogistics)), Is.EqualTo(NewWarehouseOfLogistics),
                "A Delivery read by its id is missing or names another Portfolio than the one it was stored with. "
                + "Access to a Delivery is decided by its Portfolio. Read it with its PortfolioId.");
        }

        private static Delivery ADelivery((string Name, int PortfolioId) ofAPortfolio)
            => new(ofAPortfolio.Name, TheDayTheyAreDue, ofAPortfolio.PortfolioId);

        private IEnumerable<string> NavigationsFromADeliveryToAPortfolio()
        {
            using var scope = harness.NewScope();
            return [.. Database(scope).Model.FindEntityType(typeof(Delivery))!.GetNavigations()
                .Where(navigation => navigation.TargetEntityType.ClrType == typeof(Portfolio))
                .Select(navigation => navigation.Name)];
        }

        private static IEnumerable<string> MembersOfADeliveryHoldingAPortfolio()
            => typeof(Delivery).GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(property => property.PropertyType == typeof(Portfolio))
                .Select(property => property.Name);

        private async Task WhenThePortfolioIsDeleted(int portfolioId)
        {
            using var scope = harness.NewScope();
            var units = UnitPorts.Store(scope);
            units.Remove(UnitId.ForPortfolio(portfolioId));
            await units.SaveChanges();
        }

        private List<(string, int)> AllStoredDeliveries()
        {
            using var scope = harness.NewScope();
            return [.. Database(scope).Deliveries.AsNoTracking().AsEnumerable().Select(NameAndPortfolio)];
        }

        private List<(string, int)> DeliveriesReadFor(int portfolioId)
        {
            using var scope = harness.NewScope();
            return [.. Deliveries(scope).GetByPortfolioAsync(portfolioId).Select(NameAndPortfolio)];
        }

        private (string, int)? DeliveryReadById(int deliveryId)
        {
            using var scope = harness.NewScope();
            return Deliveries(scope).GetById(deliveryId) is { } delivery ? NameAndPortfolio(delivery) : null;
        }

        private int IdOf((string Name, int PortfolioId) delivery)
        {
            using var scope = harness.NewScope();
            return Database(scope).Deliveries.Where(stored => stored.Name == delivery.Name).Select(stored => stored.Id).Single();
        }

        private static (string, int) NameAndPortfolio(Delivery delivery) => (delivery.Name, delivery.PortfolioId);

        private static LighthouseAppContext Database(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

        private static IDeliveryRepository Deliveries(IServiceScope scope) => scope.ServiceProvider.GetRequiredService<IDeliveryRepository>();
    }
}
