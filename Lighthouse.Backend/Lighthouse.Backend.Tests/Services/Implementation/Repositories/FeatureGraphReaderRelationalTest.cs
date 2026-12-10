using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Dependencies;
using Lighthouse.Backend.Models.Forecast;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    /// <summary>
    /// What the histogram-free read of every Feature hands back on a real relational database: the graph the
    /// dependency decision reads, shared Teams and Portfolios as single objects, and no forecast results.
    /// </summary>
    [TestFixture]
    [Category("epic-6400-fast-with-many-features")]
    [Category("slice-03")]
    public class FeatureGraphReaderRelationalTest
    {
        private SqliteConnection connection = null!;
        private DbContextOptions<LighthouseAppContext> options = null!;
        private static readonly string[] SearchThenCheckout = ["SEARCH-1", "CHECKOUT-1"];
        private static readonly string[] PlatformAndPayments = ["Platform", "Payments"];
                private static readonly string[] JustSearch = ["SEARCH-1"];

        private int checkoutId;
        private int atlasId;

        [SetUp]
        public async Task SetUp()
        {
            connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();
            options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite(connection).AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance).Options;

            using (var context = AContext())
            {
                context.Database.EnsureCreated();
            }

            await SeedTwoPortfoliosSharingATeam();
        }

        [TearDown]
        public void TearDown()
        {
            connection.Dispose();
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public void Every_Feature_comes_back_in_the_order_the_ordering_gives_it()
        {
            var read = TheGraph(out _);

            Assert.That(read.Select(feature => feature.ReferenceId), Is.EqualTo(SearchThenCheckout));
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public void Each_Feature_brings_what_the_dependency_decision_reads_and_the_forecast_headers()
        {
            var read = TheGraph(out _);
            var checkout = read.Single(feature => feature.Id == checkoutId);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(checkout.Portfolios.Select(portfolio => portfolio.Name), Is.EquivalentTo(PlatformAndPayments));
                Assert.That(checkout.FeatureWork.Select(work => work.TeamId), Is.EqualTo(new[] { atlasId }));
                Assert.That(checkout.DependsOnReferences.Select(reference => reference.ReferenceId), Is.EqualTo(JustSearch));
            }
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public void A_Team_and_a_Portfolio_shared_by_several_Features_are_one_object()
        {
            var read = TheGraph(out _);

            var teams = read.SelectMany(feature => feature.FeatureWork).Select(work => work.TeamId).Distinct().ToList();
            var portfolios = read.SelectMany(feature => feature.Portfolios).Distinct().ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(teams, Has.Count.EqualTo(1), "The shared Team was brought under more than one id.");
                Assert.That(portfolios, Has.Count.EqualTo(2), "Each row got its own copy of a shared Portfolio.");
            }
        }

        [Test]
        [Category("contract-shape:bounded-change")]
        public void Nothing_read_is_tracked_so_nothing_can_reach_a_save()
        {
            TheGraph(out var context);

            Assert.That(context.ChangeTracker.Entries(), Is.Empty);
        }

        private IReadOnlyList<Feature> TheGraph(out LighthouseAppContext context)
        {
            context = AContext();
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(o => o.Order(It.IsAny<IEnumerable<Feature>>()))
                .Returns((IEnumerable<Feature> features) => features.OrderByDescending(feature => feature.ReferenceId, StringComparer.Ordinal));

            return new FeatureRepository(context, ordering.Object, NullLogger<FeatureRepository>.Instance).WholeGraphWithoutHistograms();
        }

        private LighthouseAppContext AContext()
            => new(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());

        private async Task SeedTwoPortfoliosSharingATeam()
        {
            using var context = AContext();
            var team = new Team { Name = "Atlas", StoredOn = AConnection("Atlas") };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            var platform = new Portfolio { Name = "Platform", StoredOn = AConnection("Platform") };
            var payments = new Portfolio { Name = "Payments", StoredOn = AConnection("Payments") };

            var checkout = new Feature([new FeatureDependencyReference(0, "SEARCH-1", DependencySource.TrackerLink)])
            {
                Name = "Checkout",
                ReferenceId = "CHECKOUT-1",
                Order = "1",
            };
            checkout.FeatureWork.Add(new FeatureWork(team, 3, 3, checkout));
            checkout.Portfolios.AddRange([platform, payments]);

            var search = new Feature(team, 2) { Name = "Search", ReferenceId = "SEARCH-1", Order = "2" };
            search.Portfolios.Add(platform);

            context.Features.AddRange(checkout, search);
            await context.SaveChangesAsync();

            AddForecasts(context, checkout, team);
            AddForecasts(context, search, team);
            await context.SaveChangesAsync();

            checkoutId = checkout.Id;
            atlasId = team.Id;
        }

        private static void AddForecasts(LighthouseAppContext context, Feature feature, Team team)
        {
            var completion = new WhenForecast { FeatureId = feature.Id, TeamId = team.Id, TotalTrials = 200, CreationTime = DateTime.UtcNow };
            completion.SimulationResults.Add(new IndividualSimulationResult { Key = 9, Value = 200 });
            context.Set<WhenForecast>().Add(completion);
            context.Set<StartForecast>().Add(new StartForecast(new Dictionary<int, int> { [3] = 200 }, team, 200, DateTime.UtcNow) { FeatureId = feature.Id });
        }

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };
    }
}
