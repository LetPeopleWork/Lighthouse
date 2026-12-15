using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Decides whether an item was blocked on a day and since when, for both kinds of unit. A past day prefers the
    /// blocked spells, because the blocked rule cannot be asked of today's item: the tags and state it matches on
    /// have moved on since. An item with no spell history at all predates capture, and there the rule now is the
    /// only answer; an item with history but no spell that day was not blocked, because the absence of a spell is
    /// evidence.
    /// </summary>
    public sealed class BlockedReadingRule(bool isPastDay, IReadOnlyDictionary<int, DateTime> spellStartByItemThatDay, IReadOnlySet<int> idsWithSpellHistory)
    {
        public static bool IsPast(ILighthouseClock clock, DateOnly day) => day < clock.Today;

        public BlockedItemReading Read(WorkItemBase item, Func<bool> blockedNow, Func<bool, DateTime?> blockedSinceNow)
        {
            if (isPastDay && idsWithSpellHistory.Contains(item.Id))
            {
                var spellStart = spellStartByItemThatDay.TryGetValue(item.Id, out var start) ? start : (DateTime?)null;
                return new BlockedItemReading(item, spellStart.HasValue, spellStart);
            }

            var isBlocked = blockedNow();
            return new BlockedItemReading(item, isBlocked, blockedSinceNow(isBlocked));
        }
    }
}
