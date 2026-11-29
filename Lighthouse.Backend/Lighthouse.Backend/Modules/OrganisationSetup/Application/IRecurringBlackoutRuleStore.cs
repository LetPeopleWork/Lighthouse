using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public interface IRecurringBlackoutRuleStore
    {
        IEnumerable<RecurringBlackoutRule> GetAll();

        RecurringBlackoutRule? FindById(int id);

        bool Exists(int id);

        void Add(RecurringBlackoutRule item);

        void Remove(int id);

        Task Save();
    }
}
