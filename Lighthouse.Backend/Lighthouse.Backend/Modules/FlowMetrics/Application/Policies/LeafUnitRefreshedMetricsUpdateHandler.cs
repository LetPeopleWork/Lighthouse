using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class LeafUnitRefreshedMetricsUpdateHandler(
        IUnitReader unitReader,
        IUnitStore unitStore,
        UnitMetricsCaches caches,
        ILighthouseClock clock,
        ILogger<LeafUnitRefreshedMetricsUpdateHandler> logger)
        : IDomainEventHandler<TeamDataRefreshed>
    {
        public async Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var leafUnit = unitReader.FindTeam(domainEvent.TeamId);
            if (leafUnit == null)
            {
                return;
            }

            // The metrics go first: when the save fails, nobody is answered from the metrics of before the refresh.
            caches.Of(leafUnit).Drop(leafUnit, logger);
            leafUnit.RefreshUpdateTime(clock.Now.UtcDateTime);
            await unitStore.SaveChanges();
        }
    }
}
