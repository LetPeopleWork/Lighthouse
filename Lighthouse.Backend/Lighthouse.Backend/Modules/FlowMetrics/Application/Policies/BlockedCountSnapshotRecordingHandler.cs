using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    public class BlockedCountSnapshotRecordingHandler
        : IDomainEventHandler<TeamDataRefreshed>,
          IDomainEventHandler<UnitItemsRefreshed>
    {
        private readonly ITeamMetricsService teamMetricsService;
        private readonly IUpperUnitMetricsService upperUnitMetricsService;
        private readonly IUnitReader unitReader;
        private readonly IBlockedItemService blockedItemService;
        private readonly IBlockedCountSnapshotRepository snapshotRepository;
        private readonly ILighthouseClock clock;
        private readonly ILogger<BlockedCountSnapshotRecordingHandler> logger;

#pragma warning disable S107 // Bug #5567 adds the clock as the named seam for "which calendar day is it?"; folding it into an aggregate with the unrelated metrics services and repositories would hide it.
        public BlockedCountSnapshotRecordingHandler(
            ITeamMetricsService teamMetricsService,
            IUpperUnitMetricsService upperUnitMetricsService,
            IUnitReader unitReader,
            IBlockedItemService blockedItemService,
            IBlockedCountSnapshotRepository snapshotRepository,
            ILighthouseClock clock,
            ILogger<BlockedCountSnapshotRecordingHandler> logger)
#pragma warning restore S107
        {
            this.teamMetricsService = teamMetricsService;
            this.upperUnitMetricsService = upperUnitMetricsService;
            this.unitReader = unitReader;
            this.blockedItemService = blockedItemService;
            this.snapshotRepository = snapshotRepository;
            this.clock = clock;
            this.logger = logger;
        }

        public async Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Recording blocked-item snapshot for Team {TeamId}", domainEvent.TeamId);

            var team = unitReader.FindTeam(domainEvent.TeamId);
            if (team == null)
            {
                return;
            }

            var blockedEligibleItems = teamMetricsService.GetBlockedEligibleItemsForTeam(team);

            var blockedCount = blockedEligibleItems.Count(item => blockedItemService.IsBlocked(item, team));

            await UpsertSnapshotAsync(UnitId.Of(team), blockedCount);
        }

        public async Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
        {
            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogDebug("Recording blocked-item snapshot for upper unit {UnitId}", domainEvent.UnitId);

            var upperUnit = unitReader.FindUpperUnit(domainEvent.UnitId);
            if (upperUnit == null)
            {
                return;
            }

            var blockedEligibleFeatures = upperUnitMetricsService.GetBlockedEligibleFeaturesForPortfolio(upperUnit);

            var blockedCount = blockedEligibleFeatures.Count(item => blockedItemService.IsBlocked(item, upperUnit));

            await UpsertSnapshotAsync(UnitId.Of(upperUnit), blockedCount);
        }

        private async Task UpsertSnapshotAsync(UnitId owner, int blockedCount)
        {
            var today = clock.Today;
            var existing = snapshotRepository.GetOnDate(owner.Number, StoredUnitKind.OwnerTypeOf(owner), today);

            if (existing != null)
            {
                existing.BlockedCount = blockedCount;
            }
            else
            {
                var snapshot = new BlockedCountSnapshot
                {
                    RecordedAt = today,
                    BlockedCount = blockedCount,
                };
                snapshot.StoreUnder(owner);
                snapshotRepository.Add(snapshot);
            }

            await snapshotRepository.Save();
        }
    }
}
