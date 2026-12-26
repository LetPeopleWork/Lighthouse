using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Models.Events;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Platform.Host;
using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public sealed class WithinSleRecordingHandler(
        IUnitMetrics unitMetrics,
        ILeafUnitItems leafUnitItems,
        IUpperUnitItems upperUnitItems,
        IUnitReader unitReader,
        IWithinSleSnapshotWriter snapshotWriter,
        ILighthouseClock clock,
        ILogger<WithinSleRecordingHandler> logger)
        : IDomainEventHandler<TeamDataRefreshed>,
          IDomainEventHandler<UnitItemsRefreshed>
    {
        // Operator alerting groups recording failures by metric family; this record is a family of its own.
        private const string MetricFamily = "WithinSle";

        public async Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var leafUnit = unitReader.FindTeam(domainEvent.TeamId);
            if (leafUnit == null)
            {
                return;
            }

            await RecordAsync(leafUnit);
        }

        public async Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var upperUnit = unitReader.FindUpperUnit(domainEvent.UnitId);
            if (upperUnit == null)
            {
                return;
            }

            await RecordAsync(upperUnit);
        }

        private async Task RecordAsync(Unit unit)
        {
            var owner = UnitId.Of(unit);
            var family = WithinSleFamilies.For(unit, leafUnitItems, upperUnitItems, clock);

            try
            {
                await snapshotWriter.RecordToday(owner, family);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Within SLE snapshot recording failed for {OwnerType} {OwnerId} ({MetricFamily})",
                    StoredUnitKind.OwnerTypeOf(owner),
                    owner.Number,
                    MetricFamily);
            }
            finally
            {
                // Reading the windows warms the metrics cache under keys the widgets read too, and the refresh
                // can fire on data that is still settling; dropping what was warmed makes the widgets recompute.
                unitMetrics.DropRemembered(unit);
            }
        }
    }
}
