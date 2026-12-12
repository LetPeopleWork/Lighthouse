using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public interface IAppSettingStore
    {
        AppSetting? FindByKey(string key);

        /// <returns>The freshness value stored on the level, or null when the level or its value does not exist yet.</returns>
        int? FindFreshnessMinutes(LevelId level);

        void Add(AppSetting setting);

        void Update(AppSetting setting);

        Task Save();
    }
}
