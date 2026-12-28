using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.WorkItems.Contracts;
using Lighthouse.Backend.Platform.Host;
using Lighthouse.Backend.Services.Interfaces.Repositories;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Makes up the blocked history of a demo unit from the items blocked today, and writes it once.
    /// </summary>
    public class DemoBlockedHistory
    {
        private const int HistoryWindowDays = 14;

        private readonly IBackdatedBlockedSpells backdatedBlockedSpells;
        private readonly IBlockedCountSnapshotRepository snapshotRepository;
        private readonly ILighthouseClock clock;
        private readonly ILogger<DemoBlockedHistory> logger;

        public DemoBlockedHistory(
            IBackdatedBlockedSpells backdatedBlockedSpells,
            IBlockedCountSnapshotRepository snapshotRepository,
            ILighthouseClock clock,
            ILogger<DemoBlockedHistory> logger)
        {
            this.backdatedBlockedSpells = backdatedBlockedSpells;
            this.snapshotRepository = snapshotRepository;
            this.clock = clock;
            this.logger = logger;
        }

        public async Task BackfillAsync(UnitId owner, OwnerType ownerType, List<(int WorkItemId, DateTime? StartedDate)> blockedItems)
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
