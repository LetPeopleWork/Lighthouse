using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Contracts
{
    public interface IBlackoutPeriodService
    {
        IEnumerable<BlackoutPeriod> GetAll();

        IReadOnlyList<BlackoutPeriod> GetEffectiveBlackoutDays(DateTime windowStart, DateTime windowEnd);

        BlackoutPeriod? GetById(int id);

        Task<CalendarWriteOutcome<BlackoutPeriod>> Create(BlackoutPeriodDto dto);

        Task<CalendarWriteOutcome<BlackoutPeriod>> Update(int id, BlackoutPeriodDto dto);

        Task<CalendarWriteOutcome<int>> Delete(int id);
    }
}
