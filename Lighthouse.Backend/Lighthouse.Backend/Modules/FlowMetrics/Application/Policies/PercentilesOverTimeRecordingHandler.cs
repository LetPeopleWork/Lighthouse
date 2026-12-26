using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class PercentilesOverTimeRecordingHandler
        : IDomainEventHandler<TeamDataRefreshed>,
          IDomainEventHandler<UnitItemsRefreshed>
    {
        // Operator alerting groups failures by metric FAMILY, not by metric type: cycle time and work
        // item age are both percentile readings, so every failure this handler reports carries
        // "Percentiles". The ProcessBehavior family ships its own recorder.
        private const string MetricFamily = "Percentiles";

        private readonly IUnitMetrics unitMetrics;
        private readonly IUnitReader unitReader;
        private readonly IPercentilesOverTimeSnapshotRepository snapshotRepository;
        private readonly IPercentileSnapshotWriter snapshotWriter;
        private readonly ILogger<PercentilesOverTimeRecordingHandler> logger;

        public PercentilesOverTimeRecordingHandler(
            IUnitMetrics unitMetrics,
            IUnitReader unitReader,
            IPercentilesOverTimeSnapshotRepository snapshotRepository,
            IPercentileSnapshotWriter snapshotWriter,
            ILogger<PercentilesOverTimeRecordingHandler> logger)
        {
            this.unitMetrics = unitMetrics;
            this.unitReader = unitReader;
            this.snapshotRepository = snapshotRepository;
            this.snapshotWriter = snapshotWriter;
            this.logger = logger;
        }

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
            var families = PercentileFamilies.For(unit, unitMetrics);

            try
            {
                // Every family shares this one pass — a recorder per family would multiply the refresh
                // cost and drift from the cycle-time rows the others are meant to sit beside.
                foreach (var family in families)
                {
                    RecordFamily(owner, family);
                }

                await snapshotRepository.Save();
            }
            catch (Exception exception)
            {
                LogRecordingFailure(exception, owner);
            }
            finally
            {
                // Reading the point-in-time percentiles above warms the shared metrics cache under the
                // same (owner, window) keys the Flow Overview widgets read. Recording runs on the refresh
                // event, which can fire on partially-seeded data (e.g. demo load), so leaving those entries
                // behind would serve the UI a stale snapshot instead of a value computed on the settled data.
                // Invalidate what we warmed so the UI recomputes lazily — restoring the post-refresh
                // "cache empty, compute on first read" behaviour that predates this handler.
                unitMetrics.DropRemembered(unit);
            }
        }

        private void RecordFamily(UnitId owner, PercentileFamilyReader family)
        {
            try
            {
                snapshotWriter.RecordToday(owner, family.MetricType, family.ReadPercentiles);
            }
            catch (Exception exception)
            {
                // Contained per family so a failing family never discards the rows the other one
                // already staged — the caller's single Save() still persists them.
                LogRecordingFailure(exception, owner);
            }
        }

        private void LogRecordingFailure(Exception exception, UnitId owner)
        {
            logger.LogError(
                exception,
                "Percentile snapshot recording failed for {OwnerType} {OwnerId} ({MetricFamily})",
                StoredUnitKind.OwnerTypeOf(owner),
                owner.Number,
                MetricFamily);
        }
    }
}
