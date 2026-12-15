using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    public class BlockedHistoryQuery(
        LeafUnitBlockedHistory leafUnits,
        UpperUnitBlockedHistory upperUnits,
        IBlockedCountSnapshotRepository capturedCounts,
        ILogger<BlockedHistoryQuery> logger) : IBlockedHistoryQuery
    {
        public IReadOnlyList<BlockedItemReading> BlockedItemsAt(Unit unit, DateOnly day)
        {
            var (readings, rebuilt) = unit switch
            {
                Team leafUnit => (leafUnits.BlockedItemsAt(leafUnit, day), leafUnits.IsPast(day)),
                Portfolio upperUnit => (upperUnits.BlockedItemsAt(upperUnit, day), upperUnits.IsPast(day)),
                _ => throw NoHistoryFor(unit),
            };

            if (rebuilt)
            {
                ReconcileWithCapturedCount(UnitId.Of(unit), day, readings.Count);
            }

            return readings;
        }

        public IReadOnlyList<BlockedItemReading> InProgressAsOf(Unit unit, DateTime asOfDate)
            => unit switch
            {
                Team leafUnit => leafUnits.InProgressAsOf(leafUnit, asOfDate),
                Portfolio upperUnit => upperUnits.InProgressAsOf(upperUnit, asOfDate),
                _ => throw NoHistoryFor(unit),
            };

        public IReadOnlyList<BlockedCountPoint> CountHistory(UnitId unit, DateOnly start, DateOnly end)
            => [.. BlockedCountSeriesBuilder
                .BuildDailySeries(capturedCounts, unit.Number, StoredUnitKind.OwnerTypeOf(unit), start, end)
                .Select(count => new BlockedCountPoint(count.RecordedAt, count.BlockedCount))];

        // The blocked list for a past day is rebuilt from the blocked spells. Where a count was also captured
        // on that day, the two should agree; when they do not, some transitions were never recorded and the
        // rebuilt list is wrong, so say so in a warning rather than serve it silently.
        private void ReconcileWithCapturedCount(UnitId unit, DateOnly day, int rebuiltCount)
        {
            var ownerType = StoredUnitKind.OwnerTypeOf(unit);
            var captured = capturedCounts.GetOnDate(unit.Number, ownerType, day);

            if (captured is null || captured.BlockedCount == rebuiltCount)
            {
                return;
            }

            // Stryker disable once all: diagnostic log text is not behaviour (the guard condition above is what matters)
            logger.LogWarning(
                "Blocked-membership reconstruction for {OwnerType} {OwnerId} at {Date:yyyy-MM-dd} diverged from the captured snapshot (reconstructed {ReconstructedCount}, snapshot {SnapshotCount}); a transition-capture gap is likely.",
                ownerType, unit.Number, day, rebuiltCount, captured.BlockedCount);
        }

        private static ArgumentException NoHistoryFor(Unit unit)
            => new($"WHAT: blocked history was asked for a unit of type {unit.GetType().Name}, which is neither a leaf unit nor an upper unit. WHY: each kind keeps its blocked spells in its own place. HOW: ask with a Team or a Portfolio.", nameof(unit));
    }
}
