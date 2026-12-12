using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Persistence;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems.Adapters.Persistence
{
    /// <summary>Which Portfolios a Team does work for, read from the work the Features record, on a real relational database.</summary>
    public class FeatureWorkReaderTest
    {
        private SqliteConnection sqlite = null!;
        private DbContextOptions<LighthouseAppContext> options = null!;
        private LighthouseAppContext context = null!;

        [SetUp]
        public void SetUp()
        {
            sqlite = new SqliteConnection("DataSource=:memory:");
            sqlite.Open();
            options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite(sqlite).AddInterceptors(ConnectionsOfUnitsAreStoredFirst.Instance).Options;
            context = new LighthouseAppContext(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());
            context.Database.EnsureCreated();
        }

        [TearDown]
        public void TearDown()
        {
            context.Dispose();
            sqlite.Dispose();
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamLinkedOnlyThroughFeatureWork_ReturnsPortfolio()
        {
            var connection = CreateConnection();
            var team = new Team { Name = "Team1", StoredOn = connection };
            context.Teams.Add(team);
            await context.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", StoredOn = connection };
            var feature = new Feature { Name = "Feature", Order = "12" };
            feature.FeatureWork.Add(new FeatureWork(team, 12, 37, feature));
            feature.IsHeldBy(portfolio);
            context.Features.AddRange(feature);

            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();
            var portfolioId = portfolio.Id;

            context.ChangeTracker.Clear();

            var portfolioIds = Subject().GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.EqualTo(new[] { portfolioId }));
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamWorksOnSeveralFeaturesOfSamePortfolio_ReturnsPortfolioOnce()
        {
            var connection = CreateConnection();
            var team = new Team { Name = "Team1", StoredOn = connection };
            context.Teams.Add(team);
            await context.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", StoredOn = connection };

            foreach (var featureName in new[] { "First", "Second" })
            {
                var feature = new Feature { Name = featureName, Order = "12" };
                feature.FeatureWork.Add(new FeatureWork(team, 1, 2, feature));
                feature.IsHeldBy(portfolio);
                context.Features.AddRange(feature);
            }

            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            var portfolioIds = Subject().GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.EqualTo(new[] { portfolio.Id }));
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamSharesAFeatureWithAnotherTeam_ReturnsPortfolio()
        {
            var connection = CreateConnection();
            var team = new Team { Name = "Team1", StoredOn = connection };
            var otherTeam = new Team { Name = "Team2", StoredOn = connection };
            context.Teams.AddRange(team, otherTeam);
            await context.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", StoredOn = connection };
            var feature = new Feature { Name = "Feature", Order = "12" };
            feature.FeatureWork.Add(new FeatureWork(team, 5, 10, feature));
            feature.FeatureWork.Add(new FeatureWork(otherTeam, 7, 10, feature));
            feature.IsHeldBy(portfolio);
            context.Features.AddRange(feature);

            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            var portfolioIds = Subject().GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.EquivalentTo([portfolio.Id]));
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamWorksOnNoneOfThePortfoliosFeatures_ReturnsNothing()
        {
            var connection = CreateConnection();
            var team = new Team { Name = "Team1", StoredOn = connection };
            var otherTeam = new Team { Name = "Team2", StoredOn = connection };
            context.Teams.AddRange(team, otherTeam);
            await context.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", StoredOn = connection };
            var feature = new Feature { Name = "Feature", Order = "12" };
            feature.FeatureWork.Add(new FeatureWork(otherTeam, 12, 37, feature));
            feature.IsHeldBy(portfolio);
            context.Features.AddRange(feature);

            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            var portfolioIds = Subject().GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.Empty);
        }

        [Test]
        public async Task GetPortfolioIdsForTeams_SeveralTeamsSharingAPortfolio_ReturnsEachOfTheirPortfoliosOnce()
        {
            var connection = CreateConnection();
            var payments = new Team { Name = "Payments", StoredOn = connection };
            var ledger = new Team { Name = "Ledger", StoredOn = connection };
            var onboarding = new Team { Name = "Onboarding", StoredOn = connection };
            var elsewhere = new Team { Name = "Elsewhere", StoredOn = connection };
            context.Teams.AddRange(payments, ledger, onboarding, elsewhere);
            await context.SaveChangesAsync();

            var shared = APortfolioWorkedOnBy("Shared", connection, payments, ledger);
            var ownedByOnboarding = APortfolioWorkedOnBy("Onboarding", connection, onboarding);
            var unrelated = APortfolioWorkedOnBy("Unrelated", connection, elsewhere);
            context.Portfolios.AddRange(shared, ownedByOnboarding, unrelated);
            await context.SaveChangesAsync();

            context.ChangeTracker.Clear();

            var portfolioIds = Subject().GetPortfolioIdsForTeams([payments.Id, ledger.Id, onboarding.Id]);

            Assert.That(portfolioIds, Is.EquivalentTo(new[] { shared.Id, ownedByOnboarding.Id }));
        }

        [Test]
        public async Task FeaturesWithTheirWork_AskedOutOfOrder_AnswersThemInIdOrderWithTheirWork()
        {
            var connection = CreateConnection();
            var team = new Team { Name = "Team1", StoredOn = connection };
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            var first = new Feature { Name = "First", Order = "1" };
            first.FeatureWork.Add(new FeatureWork(team, 3, 5, first));
            var second = new Feature { Name = "Second", Order = "2" };
            context.Features.AddRange(first, second);
            await context.SaveChangesAsync();
            context.ChangeTracker.Clear();

            var features = await Subject().FeaturesWithTheirWork([second.Id, first.Id]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(features.Select(feature => feature.Id), Is.EqualTo(new[] { first.Id, second.Id }));
                Assert.That(features[0].FeatureWork, Has.Count.EqualTo(1));
            }
        }

        private FeatureWorkReader Subject() => new(context);

        private Portfolio APortfolioWorkedOnBy(string name, WorkTrackingSystemConnection connection, params Team[] teams)
        {
            var portfolio = new Portfolio { Name = name, StoredOn = connection };

            foreach (var team in teams)
            {
                var feature = new Feature { Name = $"{name} for {team.Name}", Order = "12" };
                feature.FeatureWork.Add(new FeatureWork(team, 1, 2, feature));
                feature.IsHeldBy(portfolio);
                context.Features.AddRange(feature);
            }

            return portfolio;
        }

        private static WorkTrackingSystemConnection CreateConnection()
        {
            return new WorkTrackingSystemConnection
            {
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Name = "Connection"
            };
        }
    }
}
