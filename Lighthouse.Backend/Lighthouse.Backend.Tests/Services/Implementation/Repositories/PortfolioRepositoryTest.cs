using Lighthouse.Backend.Tests.TestDoubles;
using System.Data.Common;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Encryption;
using Lighthouse.Backend.Services.Implementation.Repositories;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;

namespace Lighthouse.Backend.Tests.Services.Implementation.Repositories
{
    public class PortfolioRepositoryTest() : IntegrationTestBase
    {
        [Test]
        public async Task GetProjectById_ProjectHasInvolvedTeams_LoadsCorrectlyFromDatabase()
        {
            var subject = CreateSubject();

            var workTrackingSystemConnection = new WorkTrackingSystemConnection
            {
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Name = "Connection"
            };

            workTrackingSystemConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Key", Value = "Value" });


            var project = new Portfolio { Name = "Name", WorkTrackingSystemConnection = workTrackingSystemConnection };

            var team = new Team { Name = "Team1", WorkTrackingSystemConnection = workTrackingSystemConnection };

            DatabaseContext.Teams.Add(team);
            await DatabaseContext.SaveChangesAsync();

            var feature = new Feature { Name = "Feature", Order = "12" };
            feature.FeatureWork.Add(new FeatureWork(team, 12, 37, feature));

            feature.IsHeldBy(project);
            DatabaseContext.Features.AddRange(feature);

            // Act
            subject.Add(project);
            await subject.Save();

            var foundProject = subject.GetById(project.Id);
            
            using (Assert.EnterMultipleScope())
            {
                Assert.That(foundProject, Is.EqualTo(project));
                Assert.That(Feature.LeafUnitIdsOf(FeaturesOfPortfolio(foundProject!.Id)), Is.EqualTo([team.Id]));
            }
        }

        [Test]
        public async Task GetProjectById_ProjectHasFeatures_LoadsCorrectlyFromDatabase()
        {
            var subject = CreateSubject();

            var workTrackingSystemConnection = new WorkTrackingSystemConnection
            {
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Name = "Connection"
            };

            workTrackingSystemConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Key", Value = "Value" });

            var project = new Portfolio { Name = "Name", WorkTrackingSystemConnection = workTrackingSystemConnection };
            var feature = new Feature { Name = "MyFeature", Order = "12" };

            feature.IsHeldBy(project);
            DatabaseContext.Features.AddRange(feature);

            // Act
            subject.Add(project);
            await subject.Save();

            var foundProject = subject.GetById(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(foundProject, Is.EqualTo(project));
                Assert.That(FeaturesOfPortfolio(foundProject!.Id), Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void GetById_NoPortfolioHasThatId_ReturnsNothing()
        {
            Assert.That(CreateSubject().GetById(4711), Is.Null);
        }

        [Test]
        public void Remove_NoPortfolioHasThatId_RemovesNothingAndDoesNotFail()
        {
            Assert.DoesNotThrow(() => CreateSubject().Remove(4711));
        }

        [Test]
        public async Task AddOverrideSetting_SavesCorrectly()
        {
            var subject = CreateSubject();

            var workTrackingSystemConnection = new WorkTrackingSystemConnection
            {
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Name = "Connection"
            };

            workTrackingSystemConnection.Options.Add(new WorkTrackingSystemConnectionOption { Key = "Key", Value = "Value" });

            var project = new Portfolio { Name = "Name", WorkTrackingSystemConnection = workTrackingSystemConnection };

            project.OverrideRealChildCountStates.Add("New");
            project.OverrideRealChildCountStates.Add("AnalysisInProgress");

            // Act
            subject.Add(project);
            await subject.Save();

            var foundProject = subject.GetById(project.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(foundProject.OverrideRealChildCountStates, Has.Count.EqualTo(2));
                Assert.That(foundProject.OverrideRealChildCountStates, Does.Contain("New"));
                Assert.That(foundProject.OverrideRealChildCountStates, Does.Contain("AnalysisInProgress"));
            }
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamLinkedOnlyThroughFeatureWork_ReturnsPortfolio()
        {
            var subject = CreateSubject();

            var connection = CreateConnection();
            var team = new Team { Name = "Team1", WorkTrackingSystemConnection = connection };
            DatabaseContext.Teams.Add(team);
            await DatabaseContext.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", WorkTrackingSystemConnection = connection };
            var feature = new Feature { Name = "Feature", Order = "12" };
            feature.FeatureWork.Add(new FeatureWork(team, 12, 37, feature));
            feature.IsHeldBy(portfolio);
            DatabaseContext.Features.AddRange(feature);

            subject.Add(portfolio);
            await subject.Save();
            var portfolioId = portfolio.Id;

            DatabaseContext.ChangeTracker.Clear();

            var portfolioIds = subject.GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.EqualTo(new[] { portfolioId }));
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamWorksOnSeveralFeaturesOfSamePortfolio_ReturnsPortfolioOnce()
        {
            var subject = CreateSubject();

            var connection = CreateConnection();
            var team = new Team { Name = "Team1", WorkTrackingSystemConnection = connection };
            DatabaseContext.Teams.Add(team);
            await DatabaseContext.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", WorkTrackingSystemConnection = connection };

            foreach (var featureName in new[] { "First", "Second" })
            {
                var feature = new Feature { Name = featureName, Order = "12" };
                feature.FeatureWork.Add(new FeatureWork(team, 1, 2, feature));
                feature.IsHeldBy(portfolio);
                DatabaseContext.Features.AddRange(feature);
            }

            subject.Add(portfolio);
            await subject.Save();

            var portfolioIds = subject.GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.EqualTo(new[] { portfolio.Id }));
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamSharesAFeatureWithAnotherTeam_ReturnsPortfolio()
        {
            var subject = CreateSubject();

            var connection = CreateConnection();
            var team = new Team { Name = "Team1", WorkTrackingSystemConnection = connection };
            var otherTeam = new Team { Name = "Team2", WorkTrackingSystemConnection = connection };
            DatabaseContext.Teams.AddRange(team, otherTeam);
            await DatabaseContext.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", WorkTrackingSystemConnection = connection };
            var feature = new Feature { Name = "Feature", Order = "12" };
            feature.FeatureWork.Add(new FeatureWork(team, 5, 10, feature));
            feature.FeatureWork.Add(new FeatureWork(otherTeam, 7, 10, feature));
            feature.IsHeldBy(portfolio);
            DatabaseContext.Features.AddRange(feature);

            subject.Add(portfolio);
            await subject.Save();

            var portfolioIds = subject.GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.EquivalentTo([portfolio.Id]));
        }

        [Test]
        public async Task GetPortfolioIdsForTeam_TeamWorksOnNoneOfThePortfoliosFeatures_ReturnsNothing()
        {
            var subject = CreateSubject();

            var connection = CreateConnection();
            var team = new Team { Name = "Team1", WorkTrackingSystemConnection = connection };
            var otherTeam = new Team { Name = "Team2", WorkTrackingSystemConnection = connection };
            DatabaseContext.Teams.AddRange(team, otherTeam);
            await DatabaseContext.SaveChangesAsync();

            var portfolio = new Portfolio { Name = "Portfolio", WorkTrackingSystemConnection = connection };
            var feature = new Feature { Name = "Feature", Order = "12" };
            feature.FeatureWork.Add(new FeatureWork(otherTeam, 12, 37, feature));
            feature.IsHeldBy(portfolio);
            DatabaseContext.Features.AddRange(feature);

            subject.Add(portfolio);
            await subject.Save();

            var portfolioIds = subject.GetPortfolioIdsForTeam(team.Id);

            Assert.That(portfolioIds, Is.Empty);
        }

        [Test]
        public async Task GetPortfolioIdsForTeams_SeveralTeamsSharingAPortfolio_ReturnsEachOfTheirPortfoliosOnce()
        {
            var subject = CreateSubject();

            var connection = CreateConnection();
            var payments = new Team { Name = "Payments", WorkTrackingSystemConnection = connection };
            var ledger = new Team { Name = "Ledger", WorkTrackingSystemConnection = connection };
            var onboarding = new Team { Name = "Onboarding", WorkTrackingSystemConnection = connection };
            var elsewhere = new Team { Name = "Elsewhere", WorkTrackingSystemConnection = connection };
            DatabaseContext.Teams.AddRange(payments, ledger, onboarding, elsewhere);
            await DatabaseContext.SaveChangesAsync();

            var shared = APortfolioWorkedOnBy("Shared", connection, payments, ledger);
            var ownedByOnboarding = APortfolioWorkedOnBy("Onboarding", connection, onboarding);
            var unrelated = APortfolioWorkedOnBy("Unrelated", connection, elsewhere);
            subject.Add(shared);
            subject.Add(ownedByOnboarding);
            subject.Add(unrelated);
            await subject.Save();

            DatabaseContext.ChangeTracker.Clear();

            var portfolioIds = subject.GetPortfolioIdsForTeams([payments.Id, ledger.Id, onboarding.Id]);

            Assert.That(portfolioIds, Is.EquivalentTo(new[] { shared.Id, ownedByOnboarding.Id }));
        }

        private Portfolio APortfolioWorkedOnBy(string name, WorkTrackingSystemConnection connection, params Team[] teams)
        {
            var portfolio = new Portfolio { Name = name, WorkTrackingSystemConnection = connection };

            foreach (var team in teams)
            {
                var feature = new Feature { Name = $"{name} for {team.Name}", Order = "12" };
                feature.FeatureWork.Add(new FeatureWork(team, 1, 2, feature));
                feature.IsHeldBy(portfolio);
                DatabaseContext.Features.AddRange(feature);
            }

            return portfolio;
        }

        [Test]
        public void PortfolioRepository_ResolvedThroughEitherPort_IsTheSameScopedInstance()
        {
            var portfolioPort = ServiceProvider.GetRequiredService<IPortfolioRepository>();
            var genericPort = ServiceProvider.GetRequiredService<IRepository<Portfolio>>();

            Assert.That(genericPort, Is.SameAs(portfolioPort));
        }

        [Test]
        public void GetById_OnARelationalDatabase_FiltersOnTheIdInTheQuery()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();
            var sent = new CommandsSentToTheStore();
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite(connection)
                .AddInterceptors(sent)
                .Options;

            using var context = new LighthouseAppContext(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());
            context.Database.EnsureCreated();
            var wanted = new Portfolio { Name = "Wanted", WorkTrackingSystemConnection = CreateConnection() };
            var held1 = new Feature { Name = "Held", Order = "1" };
            held1.IsHeldBy(wanted);
            context.Features.Add(held1);
            context.Portfolios.AddRange(wanted, new Portfolio { Name = "Other", WorkTrackingSystemConnection = CreateConnection() });
            context.SaveChanges();
            context.ChangeTracker.Clear();
            sent.Clear();

            var found = new PortfolioRepository(context, Mock.Of<ILogger<PortfolioRepository>>()).GetById(wanted.Id);

            var portfolioQuery = sent.Commands.First(command => command.Contains("FROM \"Portfolios\""));
            using (Assert.EnterMultipleScope())
            {
                Assert.That(found?.Name, Is.EqualTo("Wanted"));
                Assert.That(portfolioQuery, Does.Contain("WHERE \"p\".\"Id\" = @"));
            }
        }

        [Test]
        public void FeatureCountOf_OnARelationalDatabase_IsOneCountThatReadsNoFeature()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();
            var sent = new CommandsSentToTheStore();
            var options = new DbContextOptionsBuilder<LighthouseAppContext>()
                .UseSqlite(connection)
                .AddInterceptors(sent)
                .Options;

            using var context = new LighthouseAppContext(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());
            context.Database.EnsureCreated();
            var wanted = new Portfolio { Name = "Wanted", WorkTrackingSystemConnection = CreateConnection() };
            var held2 = new Feature { Name = "One", Order = "1" };
            held2.IsHeldBy(wanted);
            context.Features.Add(held2);
            var held3 = new Feature { Name = "Two", Order = "2" };
            held3.IsHeldBy(wanted);
            context.Features.Add(held3);
            var other = new Portfolio { Name = "Other", WorkTrackingSystemConnection = CreateConnection() };
            var held4 = new Feature { Name = "Three", Order = "3" };
            held4.IsHeldBy(other);
            context.Features.Add(held4);
            context.Portfolios.AddRange(wanted, other);
            context.SaveChanges();
            context.ChangeTracker.Clear();
            sent.Clear();

            var count = new PortfolioRepository(context, Mock.Of<ILogger<PortfolioRepository>>()).FeatureCountOf(wanted.Id);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(count, Is.EqualTo(2));
                Assert.That(sent.Commands, Has.Count.EqualTo(1));
                Assert.That(sent.Commands.Single(), Does.Contain("COUNT(*)"));
            }
        }

        [Test]
        public void FeatureCountOf_AFeatureInTwoPortfolios_IsCountedOnceByEach()
        {
            using var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();
            var options = new DbContextOptionsBuilder<LighthouseAppContext>().UseSqlite(connection).Options;

            using var context = new LighthouseAppContext(options, new Mock<ICryptoService>().Object, Mock.Of<ILogger<LighthouseAppContext>>());
            context.Database.EnsureCreated();
            var shared = new Feature { Name = "Shared", Order = "1" };
            var first = new Portfolio { Name = "First", WorkTrackingSystemConnection = CreateConnection() };
            var second = new Portfolio { Name = "Second", WorkTrackingSystemConnection = CreateConnection() };
            context.Portfolios.AddRange(first, second);
            context.SaveChanges();
            shared.IsHeldBy(first);
            context.Features.AddRange(shared);
            var held5 = new Feature { Name = "Only first", Order = "2" };
            held5.IsHeldBy(first);
            context.Features.Add(held5);
            shared.IsHeldBy(second);
            context.Features.AddRange(shared);
            context.SaveChanges();
            context.ChangeTracker.Clear();

            var repository = new PortfolioRepository(context, Mock.Of<ILogger<PortfolioRepository>>());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(repository.FeatureCountOf(first.Id), Is.EqualTo(2));
                Assert.That(repository.FeatureCountOf(second.Id), Is.EqualTo(1));
            }
        }

        private sealed class CommandsSentToTheStore : DbCommandInterceptor
        {
            private readonly List<string> commands = [];

            public IReadOnlyList<string> Commands => commands;

            public void Clear() => commands.Clear();

            public override InterceptionResult<DbDataReader> ReaderExecuting(
                DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
            {
                commands.Add(command.CommandText);
                return result;
            }
        }

        private static WorkTrackingSystemConnection CreateConnection()
        {
            return new WorkTrackingSystemConnection
            {
                WorkTrackingSystem = WorkTrackingSystems.Jira,
                Name = "Connection"
            };
        }

        private IReadOnlyList<Feature> FeaturesOfPortfolio(int portfolioId)
            => new FeatureRepository(DatabaseContext, FeatureOrderingTestHelper.FollowingTheTracker(), Mock.Of<ILogger<FeatureRepository>>()).FeaturesOfPortfolio(portfolioId);

        private PortfolioRepository CreateSubject()
        {
            return new PortfolioRepository(DatabaseContext, Mock.Of<ILogger<PortfolioRepository>>());
        }
    }
}
