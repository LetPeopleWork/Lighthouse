using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class ProcessBehaviorRecordingHandler
        : IDomainEventHandler<TeamDataRefreshed>,
          IDomainEventHandler<UnitItemsRefreshed>
    {
        private const string MetricFamily = "ProcessBehavior";

        private readonly ITeamMetricsService teamMetricsService;
        private readonly IPortfolioMetricsService portfolioMetricsService;
        private readonly IUnitReader unitReader;
        private readonly IProcessBehaviorSnapshotRepository snapshotRepository;
        private readonly IProcessBehaviorSnapshotWriter snapshotWriter;
        private readonly ILogger<ProcessBehaviorRecordingHandler> logger;

        public ProcessBehaviorRecordingHandler(
            ITeamMetricsService teamMetricsService,
            IPortfolioMetricsService portfolioMetricsService,
            IUnitReader unitReader,
            IProcessBehaviorSnapshotRepository snapshotRepository,
            IProcessBehaviorSnapshotWriter snapshotWriter,
            ILogger<ProcessBehaviorRecordingHandler> logger)
        {
            this.teamMetricsService = teamMetricsService;
            this.portfolioMetricsService = portfolioMetricsService;
            this.unitReader = unitReader;
            this.snapshotRepository = snapshotRepository;
            this.snapshotWriter = snapshotWriter;
            this.logger = logger;
        }

        public async Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var team = unitReader.FindTeam(domainEvent.TeamId);
            if (team == null)
            {
                return;
            }

            await RecordAsync(
                UnitId.Of(team),
                snapshotWriter.FamiliesFor(team),
                () => teamMetricsService.InvalidateTeamMetrics(team));
        }

        public async Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var upperUnit = unitReader.FindUpperUnit(domainEvent.UnitId);
            if (upperUnit == null)
            {
                return;
            }

            await RecordAsync(
                UnitId.Of(upperUnit),
                snapshotWriter.FamiliesFor(upperUnit),
                () => portfolioMetricsService.InvalidatePortfolioMetrics(upperUnit));
        }

        private async Task RecordAsync(
            UnitId owner,
            IReadOnlyList<ProcessBehaviorFamilyReader> families,
            Action invalidateReadCache)
        {
            try
            {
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
                // Reading the point-in-time chart above warms the shared metrics cache under the same
                // (owner, window) key the widget reads. Recording runs on the refresh event, which can
                // fire on partially-seeded data, so leaving that entry behind would serve the UI a stale
                // snapshot instead of a value computed on the settled data.
                invalidateReadCache();
            }
        }

        private void RecordFamily(UnitId owner, ProcessBehaviorFamilyReader family)
        {
            try
            {
                snapshotWriter.RecordToday(owner, family);
            }
            catch (Exception exception)
            {
                // Contained per family so a failing family never discards the rows its siblings
                // already staged — the caller's single Save() still persists them.
                LogRecordingFailure(exception, owner);
            }
        }

        private void LogRecordingFailure(Exception exception, UnitId owner)
        {
            logger.LogError(
                exception,
                "Process behaviour snapshot recording failed for {OwnerType} {OwnerId} ({MetricFamily})",
                StoredUnitKind.OwnerTypeOf(owner),
                owner.Number,
                MetricFamily);
        }
    }
}
