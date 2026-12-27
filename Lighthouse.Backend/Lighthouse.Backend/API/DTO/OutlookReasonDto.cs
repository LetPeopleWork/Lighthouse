using Lighthouse.Backend.Modules.Forecasting.Application;
using Lighthouse.Backend.Modules.Forecasting.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>A reason without a date as REST answers it.</summary>
    public record OutlookReasonDto(string Kind, int Count, IReadOnlyList<string> Names, int? Level = null)
    {
        /// <summary>The reason from the unit names a Delivery stored when it was archived, of which the reader is shown some.</summary>
        public static List<OutlookReasonDto> OfStoredTeamNames(IReadOnlyCollection<string> storedNames, IReadOnlyList<string> shownNames)
            => From(OutlookReason.OfStoredNames(storedNames, shownNames));

        public static List<OutlookReasonDto> From(IEnumerable<OutlookReason> reasons)
            => [.. reasons.Select(reason => new OutlookReasonDto(WordFor(reason.Kind), reason.Count, reason.Names, reason.Level))];

#pragma warning disable CS8524 // Every named kind has an arm, so a new one stops the build; an int cast outside the enum is no kind.
        private static string WordFor(OutlookReasonKind kind) => kind switch
        {
            OutlookReasonKind.UnitHasNoForecast => nameof(NoForecastReason.TeamHasNoForecast),
            OutlookReasonKind.ItemHasNoWorkItems => nameof(NoForecastReason.ItemHasNoWorkItems),
            OutlookReasonKind.ItemHasNoChildren => nameof(NoForecastReason.ItemHasNoChildren),
        };
#pragma warning restore CS8524
    }
}
