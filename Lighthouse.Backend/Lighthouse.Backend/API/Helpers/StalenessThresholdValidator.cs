namespace Lighthouse.Backend.API.Helpers
{
    public static class StalenessThresholdValidator
    {
        public const int MinDays = 0;
        public const int MaxDays = 365;

        public const string StalenessError = "Staleness threshold must be between 0 and 365 days.";
        public const string BlockedStalenessError = "Blocked staleness threshold must be between 0 and 365 days.";

        public static bool IsInRange(int days) => days is >= MinDays and <= MaxDays;

        public static string? Validate(int stalenessThresholdDays, int blockedStalenessThresholdDays)
        {
            if (!IsInRange(stalenessThresholdDays))
            {
                return StalenessError;
            }

            return IsInRange(blockedStalenessThresholdDays) ? null : BlockedStalenessError;
        }
    }
}
