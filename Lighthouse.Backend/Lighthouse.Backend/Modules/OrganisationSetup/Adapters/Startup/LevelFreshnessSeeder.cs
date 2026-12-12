using System.Globalization;
using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.Structure;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain.Structure;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup
{
    /// <summary>
    /// Gives every level its freshness value on the first start that has none: on an upgrade, the level's own
    /// Interval plus Refresh After from the previous release; on a new install, which has no such rows, the default.
    /// </summary>
    public sealed class LevelFreshnessSeeder(
        LighthouseAppContext context,
        IOrganisationStructureStore store,
        ILogger<LevelFreshnessSeeder> logger) : ISeeder
    {
        private static readonly Dictionary<LevelId, (string Interval, string RefreshAfter)> PreviousReleaseKeys = new()
        {
            [LevelId.Team] = (AppSettingKeys.TeamDataRefreshInterval, AppSettingKeys.TeamDataRefreshAfter),
            [LevelId.Portfolio] = (AppSettingKeys.FeaturesRefreshInterval, AppSettingKeys.FeaturesRefreshAfter),
        };

        public async Task Seed()
        {
            var structure = await store.Load(CancellationToken.None);
            var withoutValue = structure?.Levels.Where(level => level.Freshness is null).Select(level => level.Id).ToList() ?? [];
            if (structure is null || withoutValue.Count == 0)
            {
                return;
            }

            foreach (var level in withoutValue)
            {
                var freshness = await PreviousValueOf(level) ?? DataFreshness.NewInstallDefault;
                structure.SetFreshness(level, freshness);
                logger.LogInformation("Level {Level} keeps its data younger than {Minutes} minutes", level, freshness.MaxAgeMinutes);
            }

            await store.Save(structure, CancellationToken.None);
        }

        private async Task<DataFreshness?> PreviousValueOf(LevelId level)
        {
            if (!PreviousReleaseKeys.TryGetValue(level, out var keys))
            {
                return null;
            }

            var interval = await StoredMinutes(keys.Interval);
            var refreshAfter = await StoredMinutes(keys.RefreshAfter);
            return interval is null || refreshAfter is null
                ? null
                : DataFreshness.FromRefreshSettings(new RefreshSettings { Interval = interval.Value, RefreshAfter = refreshAfter.Value });
        }

        private async Task<int?> StoredMinutes(string key)
        {
            var value = await context.AppSettings.AsNoTracking().Where(setting => setting.Key == key).Select(setting => setting.Value).FirstOrDefaultAsync();
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes) ? minutes : null;
        }
    }
}
