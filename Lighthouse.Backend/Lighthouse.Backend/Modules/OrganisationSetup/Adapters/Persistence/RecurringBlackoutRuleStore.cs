using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class RecurringBlackoutRuleStore(LighthouseAppContext context) : IRecurringBlackoutRuleStore
    {
        public IEnumerable<RecurringBlackoutRule> GetAll()
        {
            return context.RecurringBlackoutRules.ToList();
        }

        public RecurringBlackoutRule? FindById(int id)
        {
            return context.RecurringBlackoutRules.SingleOrDefault(item => item.Id == id);
        }

        public bool Exists(int id)
        {
            return context.RecurringBlackoutRules.Any(item => item.Id == id);
        }

        public void Add(RecurringBlackoutRule item)
        {
            context.RecurringBlackoutRules.Add(item);
        }

        public void Remove(int id)
        {
            var item = FindById(id);

            if (item != null)
            {
                context.RecurringBlackoutRules.Remove(item);
            }
        }

        public async Task Save()
        {
            await context.SaveChangesAsync();
        }
    }
}
