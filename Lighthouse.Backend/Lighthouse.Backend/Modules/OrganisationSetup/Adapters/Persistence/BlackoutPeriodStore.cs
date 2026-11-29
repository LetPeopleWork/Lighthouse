using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class BlackoutPeriodStore(LighthouseAppContext context) : IBlackoutPeriodStore
    {
        public IEnumerable<BlackoutPeriod> GetAll()
        {
            return context.BlackoutPeriods.ToList();
        }

        public BlackoutPeriod? FindById(int id)
        {
            return context.BlackoutPeriods.SingleOrDefault(item => item.Id == id);
        }

        public bool Exists(int id)
        {
            return context.BlackoutPeriods.Any(item => item.Id == id);
        }

        public void Add(BlackoutPeriod item)
        {
            context.BlackoutPeriods.Add(item);
        }

        public void Remove(int id)
        {
            var item = FindById(id);

            if (item != null)
            {
                context.BlackoutPeriods.Remove(item);
            }
        }

        public async Task Save()
        {
            await context.SaveChangesAsync();
        }
    }
}
