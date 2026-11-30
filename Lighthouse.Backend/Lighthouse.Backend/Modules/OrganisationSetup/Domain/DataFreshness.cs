using Lighthouse.Backend.Models.AppSettings;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <summary>The oldest the data of a unit may get, in minutes, and the schedule that keeps it younger.</summary>
    public sealed class DataFreshness
    {
        public const int NewInstallDefaultMinutes = 300;

        public const string BelowOneMinute = "At least 1 minute";

        // Four checks per value keep the shipped schedule of a 240-minute value: a check every 60 minutes that
        // requests data older than 180 minutes.
        private const int ChecksPerValue = 4;

        private DataFreshness(int maxAgeMinutes)
        {
            MaxAgeMinutes = maxAgeMinutes;
        }

        public static DataFreshness NewInstallDefault { get; } = new(NewInstallDefaultMinutes);

        public int MaxAgeMinutes { get; }

        public int CheckPeriod => Math.Max(1, MaxAgeMinutes / ChecksPerValue);

        public static FreshnessCreation Create(int maxAgeMinutes)
            => maxAgeMinutes < 1
                ? new FreshnessCreation.Refused(BelowOneMinute)
                : new FreshnessCreation.Created(new DataFreshness(maxAgeMinutes));

        // A level without a stored value, or with one below 1 minute from a hand-edited database, is treated as a new install.
        public static DataFreshness StoredOrDefault(int? storedMinutes)
            => storedMinutes is { } minutes && Create(minutes) is FreshnessCreation.Created created ? created.Freshness : NewInstallDefault;

        // The sum of the two is the oldest the previous release let the data get, so the level refreshes no less often.
        public static DataFreshness FromRefreshSettings(RefreshSettings ofOneLevel)
            => new(Math.Max(1, ofOneLevel.Interval + ofOneLevel.RefreshAfter));

        // Due one check period early, so data that is not due now is still younger than the value at the next check.
        public bool IsDue(int ageMinutes) => ageMinutes >= DueAtAgeMinutes;

        // The readers that still ask for the old interval and refresh-after numbers get the schedule this value implies.
        public RefreshSettings AsRefreshSettings() => new() { Interval = CheckPeriod, RefreshAfter = DueAtAgeMinutes };

        private int DueAtAgeMinutes => MaxAgeMinutes - CheckPeriod;
    }
}
