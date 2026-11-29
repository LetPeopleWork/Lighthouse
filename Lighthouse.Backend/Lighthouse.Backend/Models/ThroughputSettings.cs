namespace Lighthouse.Backend.Models
{
    public class ThroughputSettings
    {
        public ThroughputSettings(DateTime startDate, DateTime endDate, int numberOfDays)
        {
            StartDate = startDate;
            EndDate = endDate;
            NumberOfDays = numberOfDays;
        }

        public DateTime StartDate { get; }

        public DateTime EndDate { get; }
        
        public int NumberOfDays { get; }

        /// <summary>
        /// The window a throughput history covers on the given instance day: the last <paramref name="historyDays"/> days up to
        /// and including today, or the fixed dates, each missing one falling back to the rolling window's end.
        /// </summary>
        public static ThroughputSettings For(DateOnly today, int historyDays, bool useFixedDates, DateTime? fixedStartDate, DateTime? fixedEndDate)
        {
            var todayAtMidnightUtc = InstanceCalendar.AsUtcMidnight(today);
            var startDate = todayAtMidnightUtc.AddDays(-(historyDays - 1));
            var endDate = todayAtMidnightUtc;
            var numberOfDays = historyDays;

            if (useFixedDates)
            {
                startDate = fixedStartDate ?? startDate;
                endDate = fixedEndDate ?? endDate;
                numberOfDays = (endDate - startDate).Days + 1;
            }

            return new ThroughputSettings(DateTime.SpecifyKind(startDate, DateTimeKind.Utc), DateTime.SpecifyKind(endDate, DateTimeKind.Utc), numberOfDays);
        }
    }
}
