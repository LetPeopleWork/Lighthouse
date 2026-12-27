using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// One kind of reason an item or Delivery has no date, with how many subjects it names and the unit names the reader may read.
    /// An item reason also carries the number of the level its items sit on, so the page can name them in that level's words;
    /// items of two levels are two entries.
    /// </summary>
    public record OutlookReasonDto(string Kind, int Count, IReadOnlyList<string> Names, int? Level = null)
    {
        /// <summary>One entry per kind and level: each item counted once, and the Teams as <see cref="OfTeams"/> counts them.</summary>
        public static List<OutlookReasonDto> Of(IEnumerable<NoForecastReason> reasons, UnitsOpenToReader openToReader, IReadOnlyDictionary<int, int>? levelOfItem = null)
        {
            var distinct = reasons.Distinct().ToList();
            var teams = distinct.OfType<NoForecastReason.TeamHasNoForecast>().Select(reason => reason.TeamId).ToList();

            var answer = OfTeams(teams, openToReader);
            answer.AddRange(ItemEntries(nameof(NoForecastReason.ItemHasNoWorkItems), distinct.OfType<NoForecastReason.ItemHasNoWorkItems>().Select(reason => reason.ItemId), levelOfItem));
            answer.AddRange(ItemEntries(nameof(NoForecastReason.ItemHasNoChildren), distinct.OfType<NoForecastReason.ItemHasNoChildren>().Select(reason => reason.ItemId), levelOfItem));

            return answer;
        }

        public static List<OutlookReasonDto> Of(CompletionOutlook outlook, UnitsOpenToReader openToReader, IReadOnlyDictionary<int, int>? levelOfItem = null)
            => Of(outlook is CompletionOutlook.NoForecastOutlook noForecast ? noForecast.Reasons : [], openToReader, levelOfItem);

        /// <summary>
        /// The one reason that Teams have no forecast, naming those the reader may read; empty when there is no such Team.
        /// Two Teams with one name are shown as that one name, so they count once: the count is always the names shown
        /// and the Teams that are not named.
        /// </summary>
        public static List<OutlookReasonDto> OfTeams(IReadOnlyCollection<int> teamIds, UnitsOpenToReader openToReader)
        {
            var names = openToReader.NamesOfTeams(teamIds);

            return OfTeamReason(names.Count + openToReader.CountOfUnnamedTeams(teamIds), names);
        }

        /// <summary>The same reason from the Team names a Delivery stored when it was archived, of which the reader is shown some.</summary>
        public static List<OutlookReasonDto> OfStoredTeamNames(IReadOnlyCollection<string> storedNames, IReadOnlyList<string> shownNames)
            => OfTeamReason(storedNames.Count, shownNames);

        private static List<OutlookReasonDto> OfTeamReason(int count, IReadOnlyList<string> names)
            => count == 0 ? [] : [new OutlookReasonDto(nameof(NoForecastReason.TeamHasNoForecast), count, names)];

        private static IEnumerable<OutlookReasonDto> ItemEntries(string kind, IEnumerable<int> itemIds, IReadOnlyDictionary<int, int>? levelOfItem)
            => itemIds
                .GroupBy(itemId => levelOfItem is not null && levelOfItem.TryGetValue(itemId, out var level) ? (int?)level : null)
                .OrderBy(sameLevel => sameLevel.Key)
                .Select(sameLevel => new OutlookReasonDto(kind, sameLevel.Count(), [], sameLevel.Key));
    }
}
