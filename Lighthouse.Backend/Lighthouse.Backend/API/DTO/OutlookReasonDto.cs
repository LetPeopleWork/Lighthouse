using Lighthouse.Backend.Modules.Forecasting.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>One kind of reason an item or Delivery has no date, with how many subjects it names and the unit names the reader may read.</summary>
    public record OutlookReasonDto(string Kind, int Count, IReadOnlyList<string> Names)
    {
        /// <summary>One entry per kind: each item or Team counted once, and only the Teams the reader may read named.</summary>
        public static List<OutlookReasonDto> Of(IEnumerable<NoForecastReason> reasons, UnitNames unitNames)
        {
            var distinct = reasons.Distinct().ToList();
            var teams = distinct.OfType<NoForecastReason.TeamHasNoForecast>().Select(reason => reason.TeamId).ToList();
            var withoutWorkItems = distinct.OfType<NoForecastReason.ItemHasNoWorkItems>().Count();
            var withoutChildren = distinct.OfType<NoForecastReason.ItemHasNoChildren>().Count();

            var answer = new List<OutlookReasonDto>();
            if (teams.Count > 0)
            {
                answer.Add(new OutlookReasonDto(nameof(NoForecastReason.TeamHasNoForecast), teams.Count, unitNames.NamesOf(teams)));
            }

            if (withoutWorkItems > 0)
            {
                answer.Add(new OutlookReasonDto(nameof(NoForecastReason.ItemHasNoWorkItems), withoutWorkItems, []));
            }

            if (withoutChildren > 0)
            {
                answer.Add(new OutlookReasonDto(nameof(NoForecastReason.ItemHasNoChildren), withoutChildren, []));
            }

            return answer;
        }

        public static List<OutlookReasonDto> Of(CompletionOutlook outlook, UnitNames unitNames)
            => Of(outlook is CompletionOutlook.NoForecastOutlook noForecast ? noForecast.Reasons : [], unitNames);
    }
}
