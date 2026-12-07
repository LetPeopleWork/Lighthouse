using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    /// <summary>
    /// Reading a Delivery, as the delivery routes do, leaves the forecast rows of its Features where they are: none of
    /// them, and none of their histogram rows, ends up in the change tracker. Runs on a relational database, so the
    /// rows really are stored next to the Features the read loads.
    /// </summary>
    [TestFixture]
    public class DeliveryReadTracksNoForecastRowsRelationalTest
    {
        private static readonly DateTime WhenItWasSimulated = new(2026, 11, 2, 0, 0, 0, DateTimeKind.Utc);

        private ServicePortHarness harness = null!;

        private int deliveryId;

        private int portfolioId;

        [SetUp]
        public async Task GiveTheTestItsOwnDatabaseAndADeliveryOfTwoForecastFeatures()
        {
            harness = new ServicePortHarness(services => services.AddScoped<DeliveryRepository>());

            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();

            var connection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };
            var alpha = new Team { Name = "Team Alpha", WorkTrackingSystemConnection = connection };
            var beta = new Team { Name = "Team Beta", WorkTrackingSystemConnection = connection };
            context.Teams.AddRange(alpha, beta);
            await context.SaveChangesAsync();
            var portfolio = new Portfolio { Name = "Test Portfolio", WorkTrackingSystemConnection = connection };
            var checkout = new Feature([(alpha, 3, 3)]) { Name = "Checkout", ReferenceId = "11", Order = "11" };
            var reporting = new Feature([(beta, 3, 3)]) { Name = "Reporting", ReferenceId = "12", Order = "12" };
            checkout.Portfolios.Add(portfolio);
            reporting.Portfolios.Add(portfolio);
            context.Features.AddRange(checkout, reporting);
            await context.SaveChangesAsync();

            context.Set<WhenForecast>().AddRange(
                NinetyPercentByTheTenthDay(checkout.Id, alpha.Id),
                NinetyPercentByTheTenthDay(reporting.Id, beta.Id));

            var delivery = new Delivery("Q3 Launch", WhenItWasSimulated.AddDays(10), portfolio.Id);
            delivery.ReplaceFeatures([checkout, reporting]);
            context.Deliveries.Add(delivery);
            await context.SaveChangesAsync();

            (deliveryId, portfolioId) = (delivery.Id, portfolio.Id);
        }

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        [Test]
        public void Reading_the_Deliveries_of_a_Portfolio_tracks_none_of_their_forecast_rows()
        {
            using var scope = harness.NewScope();
            var deliveries = scope.ServiceProvider.GetRequiredService<DeliveryRepository>();

            var read = deliveries.GetByPortfolioAsync(portfolioId).ToList();

            Assert.That(read.Single().Features, Has.Count.EqualTo(2), "the Delivery was read without its Features, so this check proves nothing");
            AssertNoForecastRowIsTracked(scope);
        }

        [Test]
        public void Reading_a_Delivery_by_its_id_tracks_none_of_its_forecast_rows()
        {
            using var scope = harness.NewScope();
            var deliveries = scope.ServiceProvider.GetRequiredService<DeliveryRepository>();

            var read = deliveries.GetById(deliveryId);

            Assert.That(read?.Features, Has.Count.EqualTo(2), "the Delivery was read without its Features, so this check proves nothing");
            AssertNoForecastRowIsTracked(scope);
        }

        private static void AssertNoForecastRowIsTracked(IServiceScope scope)
        {
            var tracker = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().ChangeTracker;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tracker.Entries<WhenForecast>().Count(), Is.Zero, "A Delivery read must track none of its Features' completion rows.");
                Assert.That(tracker.Entries<IndividualSimulationResult>().Count(), Is.Zero, "A Delivery read must track none of their histogram rows.");
            }
        }

        private static WhenForecast NinetyPercentByTheTenthDay(int featureId, int teamId)
        {
            var row = new WhenForecast { FeatureId = featureId, TeamId = teamId, TotalTrials = 10000, HasSufficientData = true, CreationTime = WhenItWasSimulated };
            row.SimulationResults.Add(new IndividualSimulationResult { Key = 10, Value = 9000 });
            row.SimulationResults.Add(new IndividualSimulationResult { Key = 20, Value = 1000 });

            return row;
        }
    }
}
