using Lighthouse.Backend.Models.AppSettings;

namespace Lighthouse.Backend.Modules.OrganisationSetup.Domain
{
    /// <summary>The oldest the data of a unit may get, in minutes, and the schedule that keeps it younger.</summary>
    public sealed class DataFreshness
    {
        public const int NewInstallDefaultMinutes = 300;

        private DataFreshness(int maxAgeMinutes)
        {
            MaxAgeMinutes = maxAgeMinutes;
        }

        public int MaxAgeMinutes { get; }

        public int CheckPeriod => MaxAgeMinutes;

        public static DataFreshness FromRefreshSettings(RefreshSettings ofOneLevel) => new(ofOneLevel.RefreshAfter);

        public bool IsDue(int ageMinutes) => ageMinutes >= MaxAgeMinutes;
    }
}
