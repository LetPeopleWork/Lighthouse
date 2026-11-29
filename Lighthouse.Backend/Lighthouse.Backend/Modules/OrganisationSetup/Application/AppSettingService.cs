using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.AppSettings;
using Lighthouse.Backend.Models.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Contracts;
using Lighthouse.Backend.Services.Interfaces;
using System.Globalization;
using Lighthouse.Backend.Modules.OrganisationSetup.Application;
using Lighthouse.Backend.Modules.OrganisationSetup.Application.OptionalFeatures;
using Lighthouse.Backend.Modules.OrganisationSetup.Domain;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Application
{
    public class AppSettingService(
        IAppSettingStore store,
        IOptionalFeatureReader optionalFeatureReader,
        IFeatureOrderingPolicyProvider featureOrderingPolicyProvider,
        OptionalFeatureApplierRegistry applierRegistry,
        TimeProvider timeProvider) : IAppSettingService
    {
        private const string RoundtripFormat = "O";

        private const int RemindLaterBackOffThreshold = 2;

        private static readonly TimeSpan RemindLaterCadence = TimeSpan.FromDays(7);

        private const int QuietCadenceInMonths = 6;

        public RefreshSettings GetFeatureRefreshSettings()
        {
            return CreateRefreshSettings(
                AppSettingKeys.FeaturesRefreshInterval,
                AppSettingKeys.FeaturesRefreshAfter,
                AppSettingKeys.FeaturesRefreshStartDelay);
        }

        public RefreshSettings GetTeamDataRefreshSettings()
        {
            return CreateRefreshSettings(
               AppSettingKeys.TeamDataRefreshInterval,
               AppSettingKeys.TeamDataRefreshAfter,
               AppSettingKeys.TeamDataRefreshStartDelay);
        }

        public async Task UpdateFeatureRefreshSettings(RefreshSettings refreshSettings)
        {
            await UpdateRefreshSettingsAsync(refreshSettings, AppSettingKeys.FeaturesRefreshInterval, AppSettingKeys.FeaturesRefreshAfter, AppSettingKeys.FeaturesRefreshStartDelay);
        }

        public async Task UpdateTeamDataRefreshSettings(RefreshSettings refreshSettings)
        {
            await UpdateRefreshSettingsAsync(refreshSettings, AppSettingKeys.TeamDataRefreshInterval, AppSettingKeys.TeamDataRefreshAfter, AppSettingKeys.TeamDataRefreshStartDelay);
        }

        public int GetRefreshLogRetentionRuns()
        {
            var setting = store.FindByKey(AppSettingKeys.RefreshLogRetentionRuns);
            if (setting == null || !int.TryParse(setting.Value, out var value))
            {
                return 30;
            }

            return Math.Clamp(value, 10, 200);
        }

        public async Task EnsureInstallTimestamp()
        {
            var existing = store.FindByKey(AppSettingKeys.InstallTimestamp);
            if (existing != null)
            {
                return;
            }

            var installedAt = timeProvider.GetUtcNow().ToUniversalTime();
            store.Add(new AppSetting
            {
                Key = AppSettingKeys.InstallTimestamp,
                Value = installedAt.ToString(RoundtripFormat, CultureInfo.InvariantCulture),
            });

            await store.Save();
        }

        public DateTimeOffset? GetInstallTimestamp()
        {
            var setting = store.FindByKey(AppSettingKeys.InstallTimestamp);
            if (setting == null)
            {
                return null;
            }

            if (!DateTimeOffset.TryParse(setting.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
            {
                return null;
            }

            return parsed;
        }

        public FeatureOrderingPolicy GetFeatureOrderingPolicy() => featureOrderingPolicyProvider.GetPolicy();

        // The older of the two doors onto the same switch. It records nothing itself: handing the work to
        // whoever owns the setting is what keeps one choice from being written two different ways.
        public async Task<bool> SetFeatureOrderingPolicy(FeatureOrderingPolicy policy)
        {
            var setting = optionalFeatureReader.FindByKey(OptionalFeatureKeys.FeatureOrderingKey);

            if (setting == null)
            {
                return false;
            }

            await applierRegistry.ApplierFor(setting.Key).ApplyAsync(setting, policy == FeatureOrderingPolicy.ManualOrder);

            return true;
        }

        public DateTimeOffset? GetSurveyNudgeNextEligibleAt()
        {
            var setting = store.FindByKey(AppSettingKeys.SurveyNudgeNextEligibleAt);
            if (setting == null)
            {
                return null;
            }

            if (!DateTimeOffset.TryParse(setting.Value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
            {
                return null;
            }

            return parsed;
        }

        public async Task RecordSurveyNudgeAction(SurveyNudgeAction action)
        {
            var now = timeProvider.GetUtcNow().ToUniversalTime();
            var remindLaterCount = action == SurveyNudgeAction.RemindLater ? GetRemindLaterCount() + 1 : 0;
            var nextEligibleAt = ComputeNextEligibleAt(action, now, remindLaterCount);

            UpsertSetting(AppSettingKeys.SurveyNudgeNextEligibleAt, nextEligibleAt.ToString(RoundtripFormat, CultureInfo.InvariantCulture));
            UpsertSetting(AppSettingKeys.SurveyNudgeRemindLaterCount, remindLaterCount.ToString(CultureInfo.InvariantCulture));

            await store.Save();
        }

        private static DateTimeOffset ComputeNextEligibleAt(SurveyNudgeAction action, DateTimeOffset now, int remindLaterCount)
        {
            if (action != SurveyNudgeAction.RemindLater)
            {
                return now.AddMonths(QuietCadenceInMonths);
            }

            if (remindLaterCount > RemindLaterBackOffThreshold)
            {
                return now.AddMonths(QuietCadenceInMonths);
            }

            return now.Add(RemindLaterCadence);
        }

        private int GetRemindLaterCount()
        {
            var setting = store.FindByKey(AppSettingKeys.SurveyNudgeRemindLaterCount);
            if (setting == null || !int.TryParse(setting.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count))
            {
                return 0;
            }

            return count;
        }

        private void UpsertSetting(string key, string value)
        {
            var existing = store.FindByKey(key);
            if (existing == null)
            {
                store.Add(new AppSetting { Key = key, Value = value });
                return;
            }

            existing.Value = value;
            store.Update(existing);
        }

        private async Task UpdateRefreshSettingsAsync(RefreshSettings refreshSettings, string intervalKey, string refreshAfterKey, string delayKey)
        {
            var interval = GetSettingByKey(intervalKey);
            interval.Value = refreshSettings.Interval.ToString();

            var refreshAfter = GetSettingByKey(refreshAfterKey);
            refreshAfter.Value = refreshSettings.RefreshAfter.ToString();

            var delay = GetSettingByKey(delayKey);
            delay.Value = refreshSettings.StartDelay.ToString();

            store.Update(interval);
            store.Update(refreshAfter);
            store.Update(delay);

            await store.Save();
        }

        private RefreshSettings CreateRefreshSettings(string intervalKey, string refreshAfterKey, string delayKey)
        {
            var refreshSettings = new RefreshSettings
            {
                Interval = int.Parse(GetSettingByKey(intervalKey).Value),
                RefreshAfter = int.Parse(GetSettingByKey(refreshAfterKey).Value),
                StartDelay = int.Parse(GetSettingByKey(delayKey).Value),
            };

            return refreshSettings;
        }

        private AppSetting GetSettingByKey(string key)
        {
            var setting = store.FindByKey(key);

            return setting ?? throw new ArgumentNullException(nameof(key), "Setting with Key {key} not found");
        }
    }
}
