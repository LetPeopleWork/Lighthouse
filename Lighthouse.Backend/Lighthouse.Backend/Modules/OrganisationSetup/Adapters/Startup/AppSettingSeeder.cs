using Lighthouse.Backend.Data;
using Lighthouse.Backend.Models;
using Lighthouse.Backend.Platform.Seeding;
using Microsoft.EntityFrameworkCore;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Adapters.Startup
{
    public class AppSettingSeeder(LighthouseAppContext context, ILogger<AppSettingSeeder> logger)
        : ISeeder
    {
        public async Task Seed()
        {
            logger.LogInformation("Seeding AppSettings");

            await AddDefaultSettings();
            await RemoveObsoleteSettings();
            
            await context.SaveChangesAsync();
            
            logger.LogInformation("AppSettings seeded successfully");
        }

        private async Task AddDefaultSettings()
        {
            var defaultSettings = new[]
            {
                new AppSetting { Id = 6, Key = AppSettingKeys.RefreshLogRetentionRuns, Value = "30" }
            };

            foreach (var setting in defaultSettings)
            {
                var exists = await context.AppSettings
                    .AnyAsync(s => s.Key == setting.Key);

                if (!exists)
                {
                    context.AppSettings.Add(setting);
                    logger.LogDebug("Adding AppSetting: {Key} = {Value}", setting.Key, setting.Value);
                }
            }
        }

        private async Task RemoveObsoleteSettings()
        {
            var obsoleteIds = new[] 
            { 
                9, 10, 11, 12, 13, 14, 15, 16, 17, 19, 20,
                21, 22, 23, 24, 25, 27, 28, 29, 30, 31, 32,
                33, 34, 35, 36, 38, 39, 40, 41, 42
            };

            // These rows were written at runtime with a number that other rows, which must stay, share,
            // so they can only be told apart by their key.
            var obsoleteKeys = new[]
            {
                "OptionalFeatures:HistoryFillSwitchedOnByDefault",
            };

            var toRemove = await context.AppSettings
                .Where(s => obsoleteIds.Contains(s.Id) || obsoleteKeys.Contains(s.Key))
                .ToListAsync();

            if (toRemove.Count > 0)
            {
                context.AppSettings.RemoveRange(toRemove);
                logger.LogInformation("Removing {Count} obsolete AppSettings", toRemove.Count);
            }
        }
    }
}