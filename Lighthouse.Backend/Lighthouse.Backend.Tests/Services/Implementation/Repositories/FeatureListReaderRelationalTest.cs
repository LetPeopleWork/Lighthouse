using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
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
    /// What the Features list of a Team reads on a real relational database: the Features the Team has work in,
    /// whichever Portfolio holds them, with every completion forecast and its histogram, and of the start forecasts
    /// only the Feature's own.
    /// </summary>
    [TestFixture]
    [Category("epic-6400-fast-with-many-features")]
    [Category("slice-04")]
    public class FeatureListReaderRelationalTest
    {
        private SqliteConnection connection = null!;
        private DbContextOptions<LighthouseAppContext> options = null!;

        private static readonly string[] CheckoutThenSearch = ["CHECKOUT-1", "SEARCH-1"];
        private static readonly string[] CheckoutThenPayments = ["CHECKOUT-1", "PAYMENTS-1"];

        private static readonly string[] JustPayments = ["PAYMENTS-1"];
        private static readonly string[] PlatformAndPayments = ["Platform", "Payments"];
                private static readonly string[] BothCopies = ["Copy in Payments", "Copy in Platform"];

        private int atlasId;
        private int borealisId;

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

            await SeedTwoTeamsAcrossTwoPortfolios();
        }

        [TearDown]
        public void TearDown()
        {
            connection.Dispose();
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public void A_Team_gets_the_Features_it_has_work_in_across_Portfolios_in_the_order_the_ordering_gives_them()
        {
            var read = TheFeaturesOf(atlasId, out _);

            Assert.That(read.Select(feature => feature.ReferenceId), Is.EqualTo(CheckoutThenSearch));
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public void A_Team_sharing_a_Feature_with_another_Team_gets_it_without_the_Features_it_has_no_work_in()
        {
            var read = TheFeaturesOf(borealisId, out _);

            Assert.That(read.Select(feature => feature.ReferenceId), Is.EqualTo(CheckoutThenPayments));
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public void A_Team_nothing_works_in_gets_an_empty_list()
        {
            var read = TheFeaturesOf(int.MaxValue, out _);

            Assert.That(read, Is.Empty);
        }

        [Test]
        [Category("contract-shape:unbounded-preservation")]
        public void Each_Feature_brings_all_its_Portfolios_and_the_ids_of_all_its_Teams_not_only_the_one_asked_for()
        {
            var checkout = TheFeaturesOf(atlasId, out _).Single(feature => feature.ReferenceId == "CHECKOUT-1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(checkout.UpperUnits.Select(portfolio => portfolio.Name), Is.EquivalentTo(PlatformAndPayments));
                Assert.That(checkout.FeatureWork.Select(work => work.TeamId), Is.EquivalentTo(new[] { atlasId, borealisId }));
            }
        }

        [Test]
        [Category("contract-shape:bounded-change")]
        public void Nothing_read_is_tracked_so_nothing_can_reach_a_save()
        {
            TheFeaturesOf(atlasId, out var context);

            Assert.That(context.ChangeTracker.Entries(), Is.Empty);
        }

        [Test]
        public async Task A_parent_reference_held_by_two_Features_comes_back_as_both_copies_so_the_caller_can_pick_the_readable_one()
        {
            using (var context = AContext())
            {
                var platform = context.Portfolios.Single(portfolio => portfolio.Name == "Platform");
                var payments = context.Portfolios.Single(portfolio => portfolio.Name == "Payments");
                var inPayments = new Feature { Name = "Copy in Payments", ReferenceId = "SHARED-1", Order = "8" };
                inPayments.UpperUnits.Add(payments);
                var inPlatform = new Feature { Name = "Copy in Platform", ReferenceId = "SHARED-1", Order = "9" };
                inPlatform.UpperUnits.Add(platform);
                context.Features.AddRange(inPayments, inPlatform);
                await context.SaveChangesAsync();
            }

            using var reading = AContext();
            var ordering = new Mock<IFeatureOrdering>();
            var parents = new FeatureRepository(reading, ordering.Object, NullLogger<FeatureRepository>.Instance).ParentsOf(["SHARED-1"]);

            Assert.That(parents.Select(parent => parent.Name), Is.EquivalentTo(BothCopies));
        }

        [Test]
        public void Two_upper_units_reading_one_Feature_each_answer_with_their_own_and_only_the_holder_with_the_shared_one()
        {
            var byPortfolio = TheFeaturesOfThePortfolios([PortfolioId("Platform"), PortfolioId("Payments")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(byPortfolio[PortfolioId("Platform")].Select(feature => feature.ReferenceId), Is.EqualTo(CheckoutThenSearch));
                Assert.That(byPortfolio[PortfolioId("Payments")].Select(feature => feature.ReferenceId), Is.EqualTo(JustPayments));
            }
        }

        [Test]
        public async Task A_Portfolio_with_no_Features_answers_an_empty_list_but_is_still_a_key()
        {
            using (var context = AContext())
            {
                context.Portfolios.Add(new Portfolio { Name = "Empty", StoredOn = AConnection("Empty") });
                await context.SaveChangesAsync();
            }

            var byPortfolio = TheFeaturesOfThePortfolios([PortfolioId("Empty"), PortfolioId("Platform")]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(byPortfolio.ContainsKey(PortfolioId("Empty")), Is.True);
                Assert.That(byPortfolio[PortfolioId("Empty")], Is.Empty);
                Assert.That(byPortfolio[PortfolioId("Platform")], Has.Count.EqualTo(2));
            }
        }

        [Test]
        public void No_Portfolio_asked_for_answers_an_empty_dictionary()
        {
            Assert.That(TheFeaturesOfThePortfolios([]), Is.Empty);
        }

        [Test]
        public void Every_Portfolio_asked_for_is_a_key_even_when_it_does_not_exist_or_is_asked_twice()
        {
            var platform = PortfolioId("Platform");

            var byPortfolio = TheFeaturesOfThePortfolios([platform, int.MaxValue, platform]);

            Assert.That(byPortfolio.Keys, Is.EquivalentTo(new[] { platform, int.MaxValue }));
        }

        private IReadOnlyDictionary<int, IReadOnlyList<Feature>> TheFeaturesOfThePortfolios(int[] portfolioIds)
        {
            using var context = AContext();
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(o => o.Order(It.IsAny<IEnumerable<Feature>>()))
                .Returns((IEnumerable<Feature> features) => features.OrderBy(feature => feature.ReferenceId, StringComparer.Ordinal));

            return new FeatureRepository(context, ordering.Object, NullLogger<FeatureRepository>.Instance).FeaturesOfUpperUnits(portfolioIds);
        }

        private int PortfolioId(string name)
        {
            using var context = AContext();
            return context.Portfolios.Single(portfolio => portfolio.Name == name).Id;
        }

        private IReadOnlyList<Feature> TheFeaturesOf(int teamId, out LighthouseAppContext context)
        {
            context = AContext();
            var ordering = new Mock<IFeatureOrdering>();
            ordering.Setup(o => o.Order(It.IsAny<IEnumerable<Feature>>()))
                .Returns((IEnumerable<Feature> features) => features.OrderBy(feature => feature.ReferenceId, StringComparer.Ordinal));

            return new FeatureRepository(context, ordering.Object, NullLogger<FeatureRepository>.Instance).FeaturesOfLeafUnit(teamId);
        }

        private LighthouseAppContext AContext()
            => new(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());

        private async Task SeedTwoTeamsAcrossTwoPortfolios()
        {
            using var context = AContext();
            var atlas = new Team { Name = "Atlas", StoredOn = AConnection("Atlas") };
            var borealis = new Team { Name = "Borealis", StoredOn = AConnection("Borealis") };
            context.Teams.AddRange(atlas, borealis);
            await context.SaveChangesAsync();
            var platform = new Portfolio { Name = "Platform", StoredOn = AConnection("Platform") };
            var payments = new Portfolio { Name = "Payments", StoredOn = AConnection("Payments") };

            var checkout = new Feature { Name = "Checkout", ReferenceId = "CHECKOUT-1", Order = "1" };
            checkout.FeatureWork.Add(new FeatureWork(atlas, 3, 3, checkout));
            checkout.FeatureWork.Add(new FeatureWork(borealis, 2, 2, checkout));
            checkout.UpperUnits.AddRange([platform, payments]);

            var search = new Feature(atlas, 2) { Name = "Search", ReferenceId = "SEARCH-1", Order = "2" };
            search.UpperUnits.Add(platform);

            var paymentProvider = new Feature(borealis, 2) { Name = "Payment provider", ReferenceId = "PAYMENTS-1", Order = "3" };
            paymentProvider.UpperUnits.Add(payments);

            context.Features.AddRange(checkout, search, paymentProvider);
            await context.SaveChangesAsync();
            await StoredItemHolders.GiveEachClaimedItemItsHolder(context);

            AddForecasts(context, checkout, atlas, borealis);
            AddForecasts(context, search, atlas);
            AddForecasts(context, paymentProvider, borealis);
            await context.SaveChangesAsync();

            atlasId = atlas.Id;
            borealisId = borealis.Id;
        }

        private static void AddForecasts(LighthouseAppContext context, Feature feature, params Team[] teams)
        {
            foreach (var team in teams)
            {
                var completion = new WhenForecast { FeatureId = feature.Id, TeamId = team.Id, TotalTrials = 200, CreationTime = DateTime.UtcNow };
                completion.SimulationResults.Add(new IndividualSimulationResult { Key = 9, Value = 200 });
                context.Set<WhenForecast>().Add(completion);
                context.Set<StartForecast>().Add(new StartForecast(new Dictionary<int, int> { [3] = 200 }, team, 200, DateTime.UtcNow) { FeatureId = feature.Id });
            }

            context.Set<StartForecast>().Add(new StartForecast(new Dictionary<int, int> { [2] = 200 }, null, 200, DateTime.UtcNow) { FeatureId = feature.Id });
        }

        private static WorkTrackingSystemConnection AConnection(string owner)
            => new() { Name = $"{owner} Connection", WorkTrackingSystem = WorkTrackingSystems.Jira, AuthenticationMethodKey = "pat" };
    }
}
