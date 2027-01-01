using HotChocolate;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [GraphQLName("RecurringBlackoutRule")]
    public sealed record RecurringBlackoutRuleAnswer(int Id, IReadOnlyList<DayOfWeek> Weekdays, int IntervalWeeks, DateOnly Start, DateOnly? End, string Description, string Summary)
    {
        public static RecurringBlackoutRuleAnswer Of(RecurringBlackoutRuleDto rule)
            => new(rule.Id.GetValueOrDefault(), rule.Weekdays, rule.IntervalWeeks, rule.Start, rule.End, rule.Description, rule.Summary);
    }
}
