using System.Text.Json;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    /// <summary>The list is one row of the settings, so that a backup holds it.</summary>
    public sealed class AllowedFolders(IAppSettingStore store) : IAllowedFolders
    {
        public Task<IReadOnlyList<string>> Read()
            => Task.FromResult<IReadOnlyList<string>>(store.FindByKey(AppSettingKeys.AllowedCardFolders) is { } row ? ListIn(row.Value) : []);

        public async Task Store(IReadOnlyList<string> folders)
        {
            Keep(JsonSerializer.Serialize(folders));
            await store.Save();
        }

        private static List<string> ListIn(string written) => JsonSerializer.Deserialize<List<string>>(written) ?? [];

        private void Keep(string written)
        {
            if (store.FindByKey(AppSettingKeys.AllowedCardFolders) is not { } row)
            {
                store.Add(new AppSetting { Key = AppSettingKeys.AllowedCardFolders, Value = written });
                return;
            }

            row.Value = written;
            store.Update(row);
        }
    }
}
