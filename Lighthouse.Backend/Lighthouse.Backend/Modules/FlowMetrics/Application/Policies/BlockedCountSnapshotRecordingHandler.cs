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
        private readonly ILeafUnitItems leafUnitItems;
        private readonly IUpperUnitItems upperUnitItems;
        private readonly IUnitReader unitReader;
        private readonly IBlockedItemService blockedItemService;
        private readonly IBlockedCountSnapshotRepository snapshotRepository;
        private readonly ILighthouseClock clock;
        private readonly ILogger<BlockedCountSnapshotRecordingHandler> logger;

        public BlockedCountSnapshotRecordingHandler(
            ILeafUnitItems leafUnitItems,
            IUpperUnitItems upperUnitItems,
            IUnitReader unitReader,
            IBlockedItemService blockedItemService,
            IBlockedCountSnapshotRepository snapshotRepository,
            ILighthouseClock clock,
            ILogger<BlockedCountSnapshotRecordingHandler> logger)
        {
            this.leafUnitItems = leafUnitItems;
            this.upperUnitItems = upperUnitItems;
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

            var blockedEligibleItems = leafUnitItems.ToDoOrInProgress(team);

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

            var blockedEligibleFeatures = upperUnitItems.ToDoOrInProgress(upperUnit);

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
