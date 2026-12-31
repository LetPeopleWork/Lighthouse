using Lighthouse.Backend.Cache;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Csv;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.Linear;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Application
{
    public class WorkTrackingConnectorFactory(
        IServiceProvider serviceProvider,
        ILogger<WorkTrackingConnectorFactory> logger)
        : IWorkTrackingConnectorFactory
    {
        private readonly Cache<WorkTrackingSystems, IWorkTrackingConnector> cache = new Cache<WorkTrackingSystems, IWorkTrackingConnector>();

        public IWorkTrackingConnector GetWorkTrackingConnector(WorkTrackingSystems workTrackingSystem)
        {
            logger.LogDebug("Getting Work Item Service for {WorkTrackingSystem}", workTrackingSystem);
            var workItemService = cache.Get(workTrackingSystem);

            if (workItemService != null)
            {
                return workItemService;
            }

            logger.LogDebug("Work Item Service for {WorkTrackingSystem} not found in the cache - creating", workTrackingSystem);
            workItemService = workTrackingSystem switch
            {
                WorkTrackingSystems.AzureDevOps => serviceProvider
                    .GetRequiredService<IAzureDevOpsWorkTrackingConnector>(),
                WorkTrackingSystems.Jira => serviceProvider.GetRequiredService<IJiraWorkTrackingConnector>(),
                WorkTrackingSystems.Linear => serviceProvider.GetRequiredService<ILinearWorkTrackingConnector>(),
                WorkTrackingSystems.Csv => serviceProvider.GetRequiredService<CsvWorkTrackingConnector>(),
                WorkTrackingSystems.ServiceNow => serviceProvider.GetRequiredService<IServiceNowWorkTrackingConnector>(),
                WorkTrackingSystems.KanbanAsCode => serviceProvider.GetRequiredService<IKanbanAsCodeWorkTrackingConnector>(),
                _ => throw new NotSupportedException()
            };

            cache.Store(workTrackingSystem, workItemService, TimeSpan.FromMinutes(2));

            return workItemService;
        }
    }
}
