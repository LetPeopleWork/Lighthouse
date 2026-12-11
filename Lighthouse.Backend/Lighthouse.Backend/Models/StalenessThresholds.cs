namespace Lighthouse.Backend.Models
{
    /// <summary>
    /// How many days an item may stay in a state, and how many days it may stay blocked, before it counts as stale.
    /// A save builds it with <see cref="Taking"/>, which refuses days outside 0 to 365; a row already in the database
    /// is read with <see cref="Stored"/>, which never refuses, so an old out-of-range value still loads and is still judged.
    /// </summary>
    public sealed class StalenessThresholds
    {
        public const int MinDays = 0;
        public const int MaxDays = 365;

        public const string TimeInStateRefusal = "Staleness threshold must be between 0 and 365 days.";
        public const string BlockedRefusal = "Blocked staleness threshold must be between 0 and 365 days.";

        private StalenessThresholds(int timeInStateDays, int blockedDays)
        {
            TimeInStateDays = timeInStateDays;
            BlockedDays = blockedDays;
        }

        public int TimeInStateDays { get; }

        public int BlockedDays { get; }

        /// <exception cref="InvalidValueException">A field is outside 0 to 365 days; the time-in-state field is judged first.</exception>
        public static StalenessThresholds Taking(int timeInStateDays, int blockedDays)
        {
            if (!IsInRange(timeInStateDays))
            {
                throw new InvalidValueException(TimeInStateRefusal);
            }

            if (!IsInRange(blockedDays))
            {
                throw new InvalidValueException(BlockedRefusal);
            }

            return new StalenessThresholds(timeInStateDays, blockedDays);
        }

        public static StalenessThresholds Stored(int timeInStateDays, int blockedDays) => new(timeInStateDays, blockedDays);

        private static bool IsInRange(int days) => days is >= MinDays and <= MaxDays;
    }
}
