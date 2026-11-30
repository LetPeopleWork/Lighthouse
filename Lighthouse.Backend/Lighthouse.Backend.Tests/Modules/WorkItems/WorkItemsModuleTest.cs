using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Background;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Services.Interfaces.Update;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Tests.Modules.WorkItems
{
    public class WorkItemsModuleTest
    {
        [Test]
        public void AddWorkItems_TheOneUnitRefreshRunsOnScheduleAndReachesTheStepsOfBothLevels()
        {
            var teamUpdater = new Mock<ITeamUpdater>();
            teamUpdater.As<IUnitRefreshSteps>().SetupGet(x => x.Role).Returns(LevelRole.Leaf);
            var portfolioUpdater = new Mock<IPortfolioUpdater>();
            portfolioUpdater.As<IUnitRefreshSteps>().SetupGet(x => x.Role).Returns(LevelRole.FeatureLevel);

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton(teamUpdater.Object);
            services.AddSingleton(portfolioUpdater.Object);
            services.AddWorkItems();
            using var provider = services.BuildServiceProvider();

            var unitUpdater = provider.GetRequiredService<UnitUpdater>();
            provider.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForPortfolio(6));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(provider.GetServices<IUnitRefreshSteps>(), Is.EqualTo(new object[] { teamUpdater.Object, portfolioUpdater.Object }));
                Assert.That(provider.GetRequiredService<IUnitRefresh>(), Is.SameAs(unitUpdater));
                Assert.That(provider.GetServices<IHostedService>(), Has.Member(unitUpdater));
                portfolioUpdater.As<IUnitRefreshSteps>().Verify(x => x.TriggerUpdate(6), Times.Once);
            }
        }
    }
}
