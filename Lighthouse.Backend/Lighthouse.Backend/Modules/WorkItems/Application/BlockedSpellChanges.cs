using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.WorkItems.Application
{
    /// <summary>
    /// The items of one unit whose blocked spell a refresh has to open or close, so that an item has an open spell exactly
    /// while it is blocked. Compared with the stored spells rather than with the item before the refresh, so it also
    /// reaches an item first seen blocked, one a changed rule made blocked, and one this refresh did not download. A
    /// finished item is not blocked, whatever tag it still carries.
    /// </summary>
    internal sealed record BlockedSpellChanges<TItem>(IReadOnlyList<TItem> ToOpen, IReadOnlyList<TItem> ToClose)
        where TItem : WorkItemBase
    {
        public static BlockedSpellChanges<TItem> Of(IReadOnlyCollection<TItem> items, Func<TItem, bool> matchesTheBlockedRule, IReadOnlyCollection<int> idsWithOpenSpell)
        {
            var changed = items
                .Select(item => (Item: item, IsBlocked: item.StateCategory != StateCategories.Done && matchesTheBlockedRule(item)))
                .Where(judged => judged.IsBlocked != idsWithOpenSpell.Contains(judged.Item.Id))
                .ToLookup(judged => judged.IsBlocked, judged => judged.Item);

            return new BlockedSpellChanges<TItem>([.. changed[true]], [.. changed[false]]);
        }
    }
}
