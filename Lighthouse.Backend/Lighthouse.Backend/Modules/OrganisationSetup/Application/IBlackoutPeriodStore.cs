using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public interface IBlackoutPeriodStore
    {
        IEnumerable<BlackoutPeriod> GetAll();

        BlackoutPeriod? FindById(int id);

        bool Exists(int id);

        void Add(BlackoutPeriod item);

        void Remove(int id);

        Task Save();
    }
}
