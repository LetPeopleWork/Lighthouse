using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Lighthouse.Backend.Tests.TestHelpers;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Services.Implementation.DomainEvents
{
    [TestFixture]
    public class TeamDataRefreshedGoldTest : IntegrationTestBase
    {
        private static readonly RecordingForecastUpdater Recorder = new();

        public TeamDataRefreshedGoldTest()
            : base(new GoldTestWebApplicationFactory())
        {
        }

        [SetUp]
        public void ResetRecorder()
        {
            Recorder.Reset();
        }

        [Test]
        public async Task PublishTeamDataRefreshed_TriggersForecastUpdateForEachPortfolioOfTheTeam()
        {
            await SeedDatabase();
            var seeded = await SeedTeamWithPortfolios();
            var dispatcher = ServiceProvider.GetRequiredService<IDomainEventDispatcher>();

            await dispatcher.PublishAsync(new TeamDataRefreshed(seeded.TeamId));

            Assert.That(
                Recorder.TriggeredPortfolioIds,
                Is.EquivalentTo(new[] { seeded.FirstPortfolioId, seeded.SecondPortfolioId }));
        }

        private async Task<SeededTeam> SeedTeamWithPortfolios()
        {
            var teamRepository = ServiceProvider.GetRequiredService<IRepository<Team>>();
            var portfolioRepository = ServiceProvider.GetRequiredService<IRepository<Portfolio>>();

            var team = new Team
            {
                Name = "Gold Team",
                WorkTrackingSystemConnection = new WorkTrackingSystemConnection { Name = "Connection", WorkTrackingSystem = WorkTrackingSystems.Jira },
            };

            teamRepository.Add(team);
            await teamRepository.Save();

            var first = PortfolioWorkedOnBy(team, "Gold Release A", "Connection A");
            var second = PortfolioWorkedOnBy(team, "Gold Release B", "Connection B");

            portfolioRepository.Add(first.Portfolio);
            portfolioRepository.Add(second.Portfolio);
            ServiceProvider.GetRequiredService<LighthouseAppContext>().Features.AddRange(first.Feature, second.Feature);
            await portfolioRepository.Save();

            return new SeededTeam(team.Id, first.Portfolio.Id, second.Portfolio.Id);
        }

        /// <summary>
        /// A team reaches a portfolio by working on one of its features, and by nothing else. Anything
        /// that attaches the two directly is invisible to every read in production.
        /// </summary>
        private static (Portfolio Portfolio, Feature Feature) PortfolioWorkedOnBy(Team team, string portfolioName, string connectionName)
        {
            var portfolio = new Portfolio
            {
                Name = portfolioName,
                WorkTrackingSystemConnection = new WorkTrackingSystemConnection { Name = connectionName, WorkTrackingSystem = WorkTrackingSystems.Jira },
            };

            var feature = new Feature { Name = $"{portfolioName} Feature", Order = "1" };
            feature.FeatureWork.Add(new FeatureWork(team, 5, 5, feature));
            feature.IsHeldBy(portfolio);

            return (portfolio, feature);
        }

        private sealed record SeededTeam(int TeamId, int FirstPortfolioId, int SecondPortfolioId);

        private sealed class RecordingForecastUpdater : IForecastUpdater
        {
            private readonly List<int> triggeredPortfolioIds = [];

            public IReadOnlyList<int> TriggeredPortfolioIds
            {
                get
                {
                    lock (triggeredPortfolioIds)
                    {
                        return triggeredPortfolioIds.ToList();
                    }
                }
            }

            public void TriggerUpdate(int id)
            {
                lock (triggeredPortfolioIds)
                {
                    triggeredPortfolioIds.Add(id);
                }
            }

            // Refreshing a team is exactly the situation the waiting exists for, so anything reacting to a
            // team refresh reaching for the immediate path is a mistake this test should fail on.
            public void TriggerImmediateUpdate(int id)
            {
                throw new NotSupportedException("A team refresh must not forecast without waiting for the other teams of the portfolio.");
            }

            public void Reset()
            {
                lock (triggeredPortfolioIds)
                {
                    triggeredPortfolioIds.Clear();
                }
            }
        }

        private sealed class GoldTestWebApplicationFactory : TestWebApplicationFactory<Program>
        {
            protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
            {
                base.ConfigureWebHost(builder);
                builder.ConfigureServices(services =>
                {
                    services.AddSingleton<IForecastUpdater>(Recorder);
                });
            }
        }
    }
}
