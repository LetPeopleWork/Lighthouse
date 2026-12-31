using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Decides whether an item was blocked on a day and since when, for both kinds of unit. It is handed the blocked
    /// spells open on that day, which for today are the ones still open. Blocked since is always the start of a spell and
    /// never the day the item entered its state. Of two spells open on one past day, the later one was still running when
    /// that day ended.
    /// </summary>
    public sealed class BlockedReadingRule(bool isPastDay, IEnumerable<(int ItemId, DateTime EnteredAt)> spellsOpenThatDay)
    {
        // Indexed once rather than scanned per item, so a board of n items does not cost n squared.
        private readonly Dictionary<int, DateTime> spellStartByItem = spellsOpenThatDay
            .GroupBy(spell => spell.ItemId)
            .ToDictionary(group => group.Key, group => group.Max(spell => spell.EnteredAt));

        public static bool IsPast(ILighthouseClock clock, DateOnly day) => day < clock.Today;

        /// <summary>The items blocked on the day: by their spells on a past day, by the rule now on any other.</summary>
        public IReadOnlyList<BlockedItemReading> BlockedAmong<TItem>(IEnumerable<TItem> items, Func<TItem, bool> blockedNow)
            where TItem : WorkItemBase
            =>
            [
                .. items
                    .Where(item => isPastDay ? spellStartByItem.ContainsKey(item.Id) : blockedNow(item))
                    .Select(item => ReadingOf(item, isBlocked: true)),
            ];

        /// <summary>
        /// Every item with its blocked reading. A past day prefers the spells, because the blocked rule cannot be asked of
        /// today's item: the tags and state it matches on have moved on since. An item with no spell history at all
        /// predates capture, and there the rule now is the only answer; an item with history but no spell that day was not
        /// blocked, because the absence of a spell is evidence.
        /// </summary>
        public IReadOnlyList<BlockedItemReading> EachOf<TItem>(IEnumerable<TItem> items, IReadOnlySet<int> idsWithSpellHistory, Func<TItem, bool> blockedNow)
            where TItem : WorkItemBase
            =>
            [
                .. items.Select(item => ReadingOf(
                    item,
                    isPastDay && idsWithSpellHistory.Contains(item.Id) ? spellStartByItem.ContainsKey(item.Id) : blockedNow(item))),
            ];

        private BlockedItemReading ReadingOf(WorkItemBase item, bool isBlocked)
            => new(item, isBlocked, isBlocked && spellStartByItem.TryGetValue(item.Id, out var start) ? start : null);
    }
}
