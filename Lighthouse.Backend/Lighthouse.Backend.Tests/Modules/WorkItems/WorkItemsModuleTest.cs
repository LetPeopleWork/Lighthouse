using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.WorkItems;
using Lighthouse.Backend.Modules.WorkItems.Adapters.Background;
using Lighthouse.Backend.Modules.WorkItems.Application.Refresh;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.UpdateQueue;
using Lighthouse.Backend.Services.Implementation.BackgroundServices.Update;
using Lighthouse.Backend.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Lighthouse.Backend.Tests.Modules.WorkItems
{
    public class WorkItemsModuleTest
    {
        [Test]
        public void AddWorkItems_TheOneUnitRefreshRunsOnScheduleAndReachesTheStepsOfBothLevels()
        {
            var queue = new Mock<IUpdateQueueService>();
            var teamUpdater = new TeamUpdater(NullLogger<TeamUpdater>.Instance, Mock.Of<IServiceScopeFactory>(), queue.Object, TimeProvider.System);
            var portfolioUpdater = new PortfolioUpdater(
                NullLogger<PortfolioUpdater>.Instance,
                Mock.Of<IServiceScopeFactory>(),
                queue.Object,
                Mock.Of<IOrphanedFeatureCleanupService>(),
                Mock.Of<IDomainEventDispatcher>(),
                Mock.Of<IForecastUpdater>(),
                TimeProvider.System);

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton(teamUpdater);
            services.AddSingleton(portfolioUpdater);
            services.AddWorkItems();
            using var provider = services.BuildServiceProvider();

            var unitUpdater = provider.GetRequiredService<UnitUpdater>();
            provider.GetRequiredService<IUnitRefresh>().TriggerUpdate(UnitId.ForPortfolio(6));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(provider.GetServices<IUnitRefreshSteps>(), Is.EqualTo(new object[] { teamUpdater, portfolioUpdater }));
                Assert.That(provider.GetRequiredService<IUnitRefresh>(), Is.SameAs(unitUpdater));
                Assert.That(provider.GetServices<IHostedService>(), Has.Member(unitUpdater));
                queue.Verify(x => x.EnqueueUpdate(UpdateType.Features, 6, It.IsAny<Func<IServiceProvider, Task>>()), Times.Once);
                queue.VerifyNoOtherCalls();
            }
        }
    }
}
