using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.Modules.Forecasting.Application
{
    /// <summary>
    /// One kind of reason an item or Delivery has no date, with how many subjects it names and the unit names the reader may read.
    /// An item reason also carries the number of the level its items sit on, so it can be named in that level's words;
    /// items of two levels are two entries.
    /// </summary>
    public sealed record OutlookReason(OutlookReasonKind Kind, int Count, IReadOnlyList<string> Names, int? Level = null)
    {
        /// <summary>One entry per kind and level: each item counted once, and the leaf units as <see cref="OfLeafUnits"/> counts them.</summary>
        public static List<OutlookReason> Of(IEnumerable<NoForecastReason> reasons, UnitsOpenToReader openToReader, IReadOnlyDictionary<int, int>? levelOfItem = null)
        {
            var distinct = reasons.Distinct().ToList();
            var leafUnits = distinct.OfType<NoForecastReason.TeamHasNoForecast>().Select(reason => reason.TeamId).ToList();

            var answer = OfLeafUnits(leafUnits, openToReader);
            answer.AddRange(ItemEntries(OutlookReasonKind.ItemHasNoWorkItems, distinct.OfType<NoForecastReason.ItemHasNoWorkItems>().Select(reason => reason.ItemId), levelOfItem));
            answer.AddRange(ItemEntries(OutlookReasonKind.ItemHasNoChildren, distinct.OfType<NoForecastReason.ItemHasNoChildren>().Select(reason => reason.ItemId), levelOfItem));

            return answer;
        }

        public static List<OutlookReason> Of(CompletionOutlook outlook, UnitsOpenToReader openToReader, IReadOnlyDictionary<int, int>? levelOfItem = null)
            => Of(outlook is CompletionOutlook.NoForecastOutlook noForecast ? noForecast.Reasons : [], openToReader, levelOfItem);

        /// <summary>
        /// The one reason that leaf units have no forecast, naming those the reader may read; empty when there is no such unit.
        /// Two units with one name are shown as that one name, so they count once: the count is always the names shown
        /// and the units that are not named.
        /// </summary>
        public static List<OutlookReason> OfLeafUnits(IReadOnlyCollection<int> leafUnitIds, UnitsOpenToReader openToReader)
        {
            var names = openToReader.NamesOfTeams(leafUnitIds);

            return OfUnitReason(names.Count + openToReader.CountOfUnnamedTeams(leafUnitIds), names);
        }

        /// <summary>The same reason from the unit names a Delivery stored when it was archived, of which the reader is shown some.</summary>
        public static List<OutlookReason> OfStoredNames(IReadOnlyCollection<string> storedNames, IReadOnlyList<string> shownNames)
            => OfUnitReason(storedNames.Count, shownNames);

        private static List<OutlookReason> OfUnitReason(int count, IReadOnlyList<string> names)
            => count == 0 ? [] : [new OutlookReason(OutlookReasonKind.UnitHasNoForecast, count, names)];

        private static IEnumerable<OutlookReason> ItemEntries(OutlookReasonKind kind, IEnumerable<int> itemIds, IReadOnlyDictionary<int, int>? levelOfItem)
            => itemIds
                .GroupBy(itemId => levelOfItem is not null && levelOfItem.TryGetValue(itemId, out var level) ? (int?)level : null)
                .OrderBy(sameLevel => sameLevel.Key)
                .Select(sameLevel => new OutlookReason(kind, sameLevel.Count(), [], sameLevel.Key));
    }
}
