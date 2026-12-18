using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    /// <remarks>
    /// The sizes of a unit's items count the items one level below, which the units there hold, so a refresh makes the
    /// metrics of every unit holding a parent of the refreshed items stale as well, and theirs in turn up to the top.
    /// </remarks>
    public class UnitItemsRefreshedMetricsInvalidationHandler(
        IUnitReader unitReader,
        IFeatureListReader items,
        IPortfolioMetricsService portfolioMetricsService) : IDomainEventHandler<UnitItemsRefreshed>
    {
        public Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var stale = new Queue<int>([domainEvent.UnitId]);
            var invalidated = new HashSet<int>();
            while (stale.TryDequeue(out var unitId))
            {
                InvalidateOnce(unitId, invalidated, stale);
            }

            return Task.CompletedTask;
        }

        private void InvalidateOnce(int unitId, HashSet<int> invalidated, Queue<int> stale)
        {
            var upperUnit = invalidated.Add(unitId) ? unitReader.FindUpperUnit(unitId) : null;
            if (upperUnit == null)
            {
                return;
            }

            portfolioMetricsService.InvalidatePortfolioMetrics(upperUnit);
            foreach (var unitAbove in UnitsHoldingTheParentsOfTheItemsOf(unitId))
            {
                stale.Enqueue(unitAbove);
            }
        }

        private IEnumerable<int> UnitsHoldingTheParentsOfTheItemsOf(int unitId)
        {
            var parentReferences = items.FeaturesOfUpperUnitWithoutTheirUpperUnits(unitId)
                .Select(item => item.ParentReferenceId)
                .Where(reference => reference.Length > 0)
                .Distinct()
                .ToList();

            return items.ParentsOf(parentReferences).SelectMany(parent => parent.PortfolioIds);
        }
    }
}
