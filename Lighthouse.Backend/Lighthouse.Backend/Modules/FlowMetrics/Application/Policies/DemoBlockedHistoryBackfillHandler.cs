using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.TrackerIntegration.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Application.Policies;
using Lighthouse.Backend.Modules.FlowMetrics.Application;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.DomainEvents;
using Lighthouse.Backend.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Lighthouse.Backend.Platform.Host;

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
          IDomainEventHandler<PortfolioFeaturesRefreshed>
    {
        private const int HistoryWindowDays = 14;

        private readonly ITeamMetricsService teamMetricsService;
        private readonly IPortfolioMetricsService portfolioMetricsService;
        private readonly IUnitReader unitReader;
        private readonly IConnectionReader connections;
        private readonly IBlockedItemService blockedItemService;
        private readonly IBackdatedBlockedSpells backdatedBlockedSpells;
        private readonly IBlockedCountSnapshotRepository snapshotRepository;
        private readonly ILighthouseClock clock;
        private readonly ILogger<DemoBlockedHistoryBackfillHandler> logger;

#pragma warning disable S107 // This demo backfill genuinely needs both metrics services, both owner repos, the connection repo (demo gate), the blocked-item service, the backdating port and the snapshot repo; grouping them into an aggregate purely to dodge the 7-param threshold would add indirection without a domain rationale (same rationale as BlockedCountSnapshotRecordingHandler + TeamMetricsController).
        public DemoBlockedHistoryBackfillHandler(
            ITeamMetricsService teamMetricsService,
            IPortfolioMetricsService portfolioMetricsService,
            IUnitReader unitReader,
            IConnectionReader connections,
            IBlockedItemService blockedItemService,
            IBackdatedBlockedSpells backdatedBlockedSpells,
            IBlockedCountSnapshotRepository snapshotRepository,
            ILighthouseClock clock,
            ILogger<DemoBlockedHistoryBackfillHandler> logger)
#pragma warning restore S107
        {
            this.teamMetricsService = teamMetricsService;
            this.portfolioMetricsService = portfolioMetricsService;
            this.unitReader = unitReader;
            this.connections = connections;
            this.blockedItemService = blockedItemService;
            this.backdatedBlockedSpells = backdatedBlockedSpells;
            this.snapshotRepository = snapshotRepository;
            this.clock = clock;
            this.logger = logger;
        }

        public async Task HandleAsync(TeamDataRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var team = unitReader.FindTeam(domainEvent.TeamId);
            if (team == null || !IsDemoOwner(team))
            {
                return;
            }

            var blockedItems = teamMetricsService.GetBlockedEligibleItemsForTeam(team)
                .Where(item => blockedItemService.IsBlocked(item, team))
                .OrderBy(item => item.Id)
                .Select(item => (item.Id, item.StartedDate))
                .ToList();

            await BackfillAsync(UnitId.Of(team), OwnerType.Team, blockedItems);
        }

        public async Task HandleAsync(PortfolioFeaturesRefreshed domainEvent, CancellationToken cancellationToken)
        {
            var portfolio = unitReader.FindPortfolio(domainEvent.PortfolioId);
            if (portfolio == null || !IsDemoOwner(portfolio))
            {
                return;
            }

            var blockedFeatures = portfolioMetricsService.GetBlockedEligibleFeaturesForPortfolio(portfolio)
                .Where(feature => blockedItemService.IsBlocked(feature, portfolio))
                .OrderBy(feature => feature.Id)
                .Select(feature => (feature.Id, feature.StartedDate))
                .ToList();

            await BackfillAsync(UnitId.Of(portfolio), OwnerType.Portfolio, blockedFeatures);
        }

        private bool IsDemoOwner(Unit owner)
        {
            var connection = connections.Find(owner.WorkTrackingSystemConnectionId);

            return connection != null
                && connection.Options.Any(option =>
                    option.Key == CsvWorkTrackingOptionNames.SynthesizeStateJourneyForDemo
                    && bool.TryParse(option.Value, out var synthesize) && synthesize);
        }

        private async Task BackfillAsync(UnitId owner, OwnerType ownerType, List<(int WorkItemId, DateTime? StartedDate)> blockedItems)
        {
            var ownerId = owner.Number;
            if (blockedItems.Count == 0)
            {
                return;
            }

            var todayDate = clock.Today;
            var today = clock.TodayAsUtcMidnight;

            var entered = SpreadEnteredDates(blockedItems, today);

            // Blocked spells for the portfolio path live in the dedicated FeatureBlockedTransition
            // keyspace. Their idempotency keys off feature-spell presence, NOT the snapshot guard
            // below: a demo portfolio can already have backdated snapshots but no feature spells, so a
            // snapshot-gated write would short-circuit and synthesize nothing on exactly the instances
            // this backfill targets. Backdating is idempotent per (portfolio, feature), so a second
            // refresh adds no spell.
            if (ownerType == OwnerType.Portfolio)
            {
                await backdatedBlockedSpells.RecordForPortfolio(owner, entered.Select(e => (FeatureId: e.WorkItemId, e.EnteredAt)).ToList());
            }

            // Idempotency: a backdated snapshot means this demo owner's snapshot history was already
            // backfilled. The guard matches the whole history window, not a single row, so it must
            // stay an existence read (an Any) and never a lookup of one.
            var alreadyBackfilled = snapshotRepository.HasSnapshotBefore(ownerId, ownerType, todayDate);

            if (alreadyBackfilled)
            {
                return;
            }

            // Stryker disable once all: diagnostic log text is not behaviour
            logger.LogInformation(
                "Backfilling demo blocked history for {OwnerType} {OwnerId} ({Count} blocked items)",
                ownerType, ownerId, blockedItems.Count);

            // Team blocked spells live in the team keyspace only. The portfolio path's item ids are
            // Feature.Ids, which collide with real WorkItem ids and would corrupt the team historic
            // blocked read (a WorkItemBlockedTransition keyed by a Feature.Id makes a never-blocked work
            // item read blocked). So only the team path writes WorkItemBlockedTransition rows; the
            // portfolio path's feature spells were written above into FeatureBlockedTransition.
            if (ownerType == OwnerType.Team)
            {
                await backdatedBlockedSpells.RecordForTeam(entered);
            }

            var earliest = entered.Min(e => e.EnteredAt).Date;
            for (var day = earliest; day <= today; day = day.AddDays(1))
            {
                var blockedCount = entered.Count(e => e.EnteredAt.Date <= day);
                UpsertSnapshot(ownerId, ownerType, DateOnly.FromDateTime(day), blockedCount);
            }

            await snapshotRepository.Save();
        }

        private static List<(int WorkItemId, DateTime EnteredAt)> SpreadEnteredDates(
            List<(int WorkItemId, DateTime? StartedDate)> blockedItems, DateTime today)
        {
            var count = blockedItems.Count;

            return blockedItems
                .Select((item, index) =>
                {
                    // Spread blocked-since across the window so the count climbs over time instead of
                    // stepping from 0 to N on a single day. Earliest item blocked longest.
                    var daysAgo = HistoryWindowDays - (int)Math.Round((double)index / count * HistoryWindowDays);
                    var enteredAt = today.AddDays(-daysAgo);

                    // Never claim an item was blocked before it was even started.
                    var startedCap = item.StartedDate?.Date;
                    if (startedCap.HasValue && enteredAt < startedCap.Value)
                    {
                        enteredAt = startedCap.Value;
                    }

                    return (item.WorkItemId, EnteredAt: enteredAt);
                })
                .ToList();
        }

        private void UpsertSnapshot(int ownerId, OwnerType ownerType, DateOnly recordedAt, int blockedCount)
        {
            var existing = snapshotRepository.GetOnDate(ownerId, ownerType, recordedAt);

            if (existing != null)
            {
                existing.BlockedCount = blockedCount;
                return;
            }

            snapshotRepository.Add(new BlockedCountSnapshot
            {
                OwnerId = ownerId,
                OwnerType = ownerType,
                RecordedAt = recordedAt,
                BlockedCount = blockedCount,
            });
        }
    }
}
