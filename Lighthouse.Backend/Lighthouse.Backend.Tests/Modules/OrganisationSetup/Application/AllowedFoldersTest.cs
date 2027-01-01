using Lighthouse.Backend.Models;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;

namespace Lighthouse.Backend.Tests.Modules.OrganisationSetup.Application
{
    [TestFixture]
    public class AllowedFoldersTest
    {
        [Test]
        public async Task TheListStoredLast_IsReadAgainFromItsOneRow()
        {
            var settings = new SettingsInMemory();
            string[] last = ["/storage/Übersicht, neu", "C:\\Users\\\"me\"\\repos"];
            await new AllowedFolders(settings).Store(["/storage/repos"]);
            await new AllowedFolders(settings).Store(last);

            var read = await new AllowedFolders(settings).Read();

            using var _ = Assert.EnterMultipleScope();
            Assert.That(read, Is.EqualTo(last));
            Assert.That(settings.Saved, Has.Count.EqualTo(1));
        }

        [Test]
        public async Task WithoutARow_NoFolderIsAllowed()
        {
            Assert.That(await new AllowedFolders(new SettingsInMemory()).Read(), Is.Empty);
        }

        /// <summary>A change counts only once it is saved, as in the database.</summary>
        private sealed class SettingsInMemory : IAppSettingStore
        {
            private readonly Dictionary<string, string> pending = [];

            public Dictionary<string, string> Saved { get; } = [];

            public AppSetting? FindByKey(string key) => Saved.TryGetValue(key, out var value) ? new AppSetting { Key = key, Value = value } : null;

            public int? FindFreshnessMinutes(LevelId level) => null;

            public void Add(AppSetting setting)
            {
                if (Saved.ContainsKey(setting.Key))
                {
                    throw new InvalidOperationException($"There is a row with the key '{setting.Key}' already.");
                }

                pending[setting.Key] = setting.Value;
            }

            public void Update(AppSetting setting) => pending[setting.Key] = setting.Value;

            public Task Save()
            {
                foreach (var (key, value) in pending)
                {
                    Saved[key] = value;
                }

                pending.Clear();
                return Task.CompletedTask;
            }
        }
    }
}
