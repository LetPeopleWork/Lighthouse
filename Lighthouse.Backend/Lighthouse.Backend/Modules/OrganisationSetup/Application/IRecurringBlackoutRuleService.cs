using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public interface IRecurringBlackoutRuleService
    {
        IEnumerable<RecurringBlackoutRuleDto> GetAll();

        Task<CalendarWriteOutcome<RecurringBlackoutRuleDto>> Create(RecurringBlackoutRuleDto dto);

        Task<CalendarWriteOutcome<RecurringBlackoutRuleDto>> Update(int id, RecurringBlackoutRuleDto dto);

        Task<CalendarWriteOutcome<int>> Delete(int id);
    }
}
