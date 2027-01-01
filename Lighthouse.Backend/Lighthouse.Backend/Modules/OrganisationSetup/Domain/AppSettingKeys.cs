using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    public static class AppSettingKeys
    {
        public const string TeamDataRefreshInterval = "PeriodicRefresh:Throughput:Interval";
        
        public const string TeamDataRefreshAfter = "PeriodicRefresh:Throughput:RefreshAfter";

        public const string TeamDataRefreshStartDelay = "PeriodicRefresh:Throughput:StartDelay";

        public const string FeaturesRefreshInterval = "PeriodicRefresh:Features:Interval";
        
        public const string FeaturesRefreshAfter = "PeriodicRefresh:Features:RefreshAfter";

        public const string FeaturesRefreshStartDelay = "PeriodicRefresh:Features:StartDelay";

        public const string RefreshLogRetentionRuns = "RefreshLog:RetentionRuns";

        public const string InstallTimestamp = "Install:Timestamp";

        public const string SurveyNudgeNextEligibleAt = "SurveyNudge:NextEligibleAt";

        public const string SurveyNudgeRemindLaterCount = "SurveyNudge:RemindLaterCount";

        public const string FeatureOrderingPolicy = "FeatureOrdering:Policy";

        public const string AllowedCardFolders = "CardFolders:Allowed";
    }
}
