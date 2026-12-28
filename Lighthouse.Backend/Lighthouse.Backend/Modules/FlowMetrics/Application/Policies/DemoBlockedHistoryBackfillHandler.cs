using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application.Policies
{
    /// <summary>
    /// Demo-only: after a demo owner refreshes, synthesizes a backdated blocked history so the
    /// Blocked Over Time chart shows a real trend and each bar drills into the items blocked at that
    /// date. The per-sync <see cref="BlockedCountSnapshotRecordingHandler"/> only ever records
    /// "today" and <see cref="WorkItemBlockedTransitionCaptureHandler"/> stamps EnteredAt = now, so a
    /// freshly-loaded demo has no history to visualise. This handler backfills that once.
    ///
    /// Gated to demo connections (SynthesizeStateJourneyForDemo = true) and idempotent (skips once a
    /// backdated snapshot exists), so it never touches a real customer's blocked data.
    /// </summary>
    public class DemoBlockedHistoryBackfillHandler
        : IDomainEventHandler<TeamDataRefreshed>,
          IDomainEventHandler<UnitItemsRefreshed>
    {
        private readonly ILeafUnitItems leafUnitItems;
        private readonly IUpperUnitItems upperUnitItems;
        private readonly IUnitReader unitReader;
        private readonly IConnectionReader connections;
        private readonly IBlockedItemService blockedItemService;
        private readonly DemoBlockedHistory history;

        public DemoBlockedHistoryBackfillHandler(
            ILeafUnitItems leafUnitItems,
            IUpperUnitItems upperUnitItems,
            IUnitReader unitReader,
            IConnectionReader connections,
            IBlockedItemService blockedItemService,
            DemoBlockedHistory history)
        {
            this.leafUnitItems = leafUnitItems;
            this.upperUnitItems = upperUnitItems;
            this.unitReader = unitReader;
            this.connections = connections;
            this.blockedItemService = blockedItemService;
            this.history = history;
        }

        public async Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var team = unitReader.FindTeam(domainEvent.TeamId);
            if (team == null || !IsDemoOwner(team))
            {
                return;
            }

            var blockedItems = leafUnitItems.ToDoOrInProgress(team)
                .Where(item => blockedItemService.IsBlocked(item, team))
                .OrderBy(item => item.Id)
                .Select(item => (item.Id, item.StartedDate))
                .ToList();

            await history.BackfillAsync(UnitId.Of(team), OwnerType.Team, blockedItems);
        }

        public async Task HandleAsync(UnitItemsRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var upperUnit = unitReader.FindUpperUnit(domainEvent.UnitId);
            if (upperUnit == null || !IsDemoOwner(upperUnit))
            {
                return;
            }

            var blockedFeatures = upperUnitItems.ToDoOrInProgress(upperUnit)
                .Where(feature => blockedItemService.IsBlocked(feature, upperUnit))
                .OrderBy(feature => feature.Id)
                .Select(feature => (feature.Id, feature.StartedDate))
                .ToList();

            await history.BackfillAsync(UnitId.Of(upperUnit), OwnerType.Portfolio, blockedFeatures);
        }

        private bool IsDemoOwner(Unit owner)
        {
            var connection = connections.Find(owner.WorkTrackingSystemConnectionId);

            return connection != null
                && connection.Options.Any(option =>
                    option.Key == CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo
                    && bool.TryParse(option.Value, out var synthesize) && synthesize);
        }
    }
}
