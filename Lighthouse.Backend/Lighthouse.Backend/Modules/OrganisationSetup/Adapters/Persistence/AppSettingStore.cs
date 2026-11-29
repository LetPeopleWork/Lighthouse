using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Persistence
{
    public sealed class AppSettingStore(LighthouseAppContext context) : IAppSettingStore
    {
        public AppSetting? FindByKey(string key)
        {
            return context.AppSettings.SingleOrDefault(setting => setting.Key == key);
        }

        public void Add(AppSetting setting)
        {
            context.AppSettings.Add(setting);
        }

        public void Update(AppSetting setting)
        {
            context.AppSettings.Update(setting);
        }

        public async Task Save()
        {
            await context.SaveChangesAsync();
        }
    }
}
