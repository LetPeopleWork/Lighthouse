using System.Diagnostics;
using HotChocolate;
using HotChocolate.Types;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Authorization;
using Lighthouse.Backend.Modules.Access.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.GraphQl
{
    [ExtendObjectType("Mutation")]
    public class ChangeBlackoutCalendarFields
    {
        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> CreateBlackoutPeriod(DateOnly start, DateOnly end, string description, [Service] IBlackoutPeriodService periods)
            => Answer(await periods.Create(Period(start, end, description)));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> EditBlackoutPeriod(int id, DateOnly start, DateOnly end, string description, [Service] IBlackoutPeriodService periods)
            => Answer(await periods.Update(id, Period(start, end, description)));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> DeleteBlackoutPeriod(int id, [Service] IBlackoutPeriodService periods)
            => Answer(await periods.Delete(id));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> CreateRecurringBlackoutRule(IReadOnlyList<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end, string description, [Service] IRecurringBlackoutRuleService rules)
            => Answer(await rules.Create(Rule(weekdays, intervalWeeks, start, end, description)));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> EditRecurringBlackoutRule(int id, IReadOnlyList<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end, string description, [Service] IRecurringBlackoutRuleService rules)
            => Answer(await rules.Update(id, Rule(weekdays, intervalWeeks, start, end, description)));

        [NeedsRight(RbacGuardRequirement.SystemAdmin)]
        [UseResolverScope]
        public async Task<SetUpPayload> DeleteRecurringBlackoutRule(int id, [Service] IRecurringBlackoutRuleService rules)
            => Answer(await rules.Delete(id));

        private static BlackoutPeriodDto Period(DateOnly start, DateOnly end, string description)
            => new() { Start = start, End = end, Description = description };

        private static RecurringBlackoutRuleDto Rule(IReadOnlyList<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end, string description)
            => new() { Weekdays = [.. weekdays], IntervalWeeks = intervalWeeks, Start = start, End = end, Description = description };

        private static SetUpPayload Answer<TEntry>(CalendarWriteOutcome<TEntry> outcome)
            => outcome switch
            {
                CalendarWriteOutcome<TEntry>.Written => SetUpPayload.Done,
                CalendarWriteOutcome<TEntry>.NotPremium => SetUpPayload.Refused(SetUpRefusal.NotPremium),
                CalendarWriteOutcome<TEntry>.NotAccepted refused => SetUpPayload.Refused(SetUpRefusal.NotAccepted(refused.Sentence)),
                CalendarWriteOutcome<TEntry>.NotFound missing => SetUpPayload.Refused(SetUpRefusal.NotFound(missing.Sentence)),
                _ => throw new UnreachableException($"No answer is written for {outcome.GetType().Name}."),
            };
    }
}
