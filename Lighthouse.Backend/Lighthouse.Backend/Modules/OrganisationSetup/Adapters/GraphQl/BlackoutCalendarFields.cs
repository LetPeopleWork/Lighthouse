using HotChocolate;
using HotChocolate.CostAnalysis.Types;
using HotChocolate.Types;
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

        [ChecksAccessItself("The organisation's calendar, the same for everybody and not about any unit.")]
        [Cost(10)]
        [SafeToCompress]
        public IReadOnlyList<RecurringBlackoutRuleAnswer> GetRecurringBlackoutRules([Service] IRecurringBlackoutRuleService rules)
            => [.. rules.GetAll().Select(RecurringBlackoutRuleAnswer.Of)];
    }
}
