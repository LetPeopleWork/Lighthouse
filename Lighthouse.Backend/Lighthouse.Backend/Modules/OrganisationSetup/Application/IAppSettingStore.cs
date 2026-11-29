using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public interface IAppSettingStore
    {
        AppSetting? FindByKey(string key);

        void Add(AppSetting setting);

        void Update(AppSetting setting);

        Task Save();
    }
}
