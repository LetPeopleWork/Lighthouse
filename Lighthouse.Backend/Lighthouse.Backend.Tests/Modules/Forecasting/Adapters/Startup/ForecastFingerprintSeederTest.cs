using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Adapters.Startup;
using Lighthouse.Backend.Modules.Forecasting.Domain;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Lighthouse.Backend.Tests.Modules.Forecasting.Adapters.Startup
{
    /// <summary>
    /// At start every Portfolio gets a forecast fingerprint record with the value its column holds, and a record whose
    /// column a rolled-back release changed takes the column's value.
    /// </summary>
    [TestFixture]
    public class ForecastFingerprintSeederTest
    {
        private ServicePortHarness harness = null!;

        [SetUp]
        public void GiveTheTestItsOwnDatabase() => harness = new ServicePortHarness();

        [TearDown]
        public void RemoveTheTestsDatabase() => harness.Dispose();

        private async Task<int> AStoredPortfolio(string name, string? fingerprintInItsColumn)
        {
            using var scope = harness.NewScope();
            var context = scope.ServiceProvider.GetRequiredService<LighthouseAppContext>();
            var connection = new WorkTrackingSystemFactory(NullLogger<WorkTrackingSystemFactory>.Instance)
                .CreateDefaultConnectionForWorkTrackingSystem(WorkTrackingSystems.Jira);
            context.WorkTrackingSystemConnections.Add(connection);
            await context.SaveChangesAsync();

            var portfolio = new Portfolio { Name = name, WorkTrackingSystemConnectionId = connection.Id, ForecastInputFingerprint = fingerprintInItsColumn };
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();
            return portfolio.Id;
        }

        private async Task WhenThePreviousReleaseWritesTheColumnOf(int portfolio, string fingerprint)
        {
            using var scope = harness.NewScope();
            await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Portfolios
                .Where(candidate => candidate.Id == portfolio)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.ForecastInputFingerprint, fingerprint));
        }

        private async Task Seeded()
        {
            using var scope = harness.NewScope();
            await new ForecastFingerprintSeeder(scope.ServiceProvider.GetRequiredService<LighthouseAppContext>()).Seed();
        }

        private async Task<IReadOnlyList<(int Portfolio, string? Fingerprint)>> TheRecords()
        {
            using var scope = harness.NewScope();
            var records = await scope.ServiceProvider.GetRequiredService<LighthouseAppContext>().Set<ForecastFingerprint>().AsNoTracking()
                .OrderBy(record => record.PortfolioId).ToListAsync();
            return [.. records.Select(record => (record.PortfolioId, record.Fingerprint))];
        }

        [Test]
        public async Task Every_Portfolio_without_a_record_gets_one_with_the_value_its_column_holds()
        {
            var roadmap = await AStoredPortfolio("Roadmap", "inputs-1");
            var checkout = await AStoredPortfolio("Checkout", null);

            await Seeded();

            Assert.That(await TheRecords(), Is.EqualTo(new[] { (roadmap, (string?)"inputs-1"), (checkout, (string?)null) }));
        }

        [Test]
        public async Task A_record_whose_column_a_rolled_back_release_changed_takes_the_columns_value_and_no_second_record_appears()
        {
            var roadmap = await AStoredPortfolio("Roadmap", "inputs-1");
            await Seeded();
            await WhenThePreviousReleaseWritesTheColumnOf(roadmap, "forgotten-by-the-previous-release");

            await Seeded();

            Assert.That(await TheRecords(), Is.EqualTo(new[] { (roadmap, (string?)"forgotten-by-the-previous-release") }));
        }
    }
}
