using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Query")]
    public class BlackoutCalendarFields
    {
        [ChecksAccessItself("The organisation's calendar, which every chart marks, the same for everybody and not about any unit.")]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<BlackoutPeriodAnswer> GetBlackoutPeriods([Service] IBlackoutPeriodService periods)
            => [.. periods.GetAll().Select(BlackoutPeriodAnswer.Of)];

        /// <summary>The days of the range on which a blackout period or a recurring rule falls, both ends included.</summary>
        [ChecksAccessItself("The organisation's calendar, the same for everybody and not about any unit.")]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<DateOnly> GetBlackoutDays(DateOnly from, DateOnly to, [Service] IBlackoutPeriodService periods)
        {
            if (from > to)
            {
                throw new GraphQLException(ErrorBuilder.New().SetMessage("Start date must be before end date.").SetCode("invalid-request").Build());
            }

            var start = from.ToDateTime(TimeOnly.MinValue);
            var end = to.ToDateTime(TimeOnly.MinValue);
            return [.. periods.GetEffectiveBlackoutDays(start, end).GetBlackoutDayIndices(start, end).Order().Select(from.AddDays)];
        }

        [ChecksAccessItself("The organisation's calendar, the same for everybody and not about any unit.")]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<RecurringBlackoutRuleAnswer> GetRecurringBlackoutRules([Service] IRecurringBlackoutRuleService rules)
            => [.. rules.GetAll().Select(RecurringBlackoutRuleAnswer.Of)];
    }
}
