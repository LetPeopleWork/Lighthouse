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
        /// and including today, or the fixed dates, a missing fixed start falling back to the rolling start and a missing
        /// fixed end to today.
        /// </summary>
        public static ThroughputSettings For(DateOnly today, int historyDays, bool useFixedDates, DateTime? fixedStartDate, DateTime? fixedEndDate)
        {
            var todayAtMidnightUtc = InstanceCalendar.AsUtcMidnight(today);
            var rollingStartDate = todayAtMidnightUtc.AddDays(-(historyDays - 1));

            if (!useFixedDates)
            {
                return new ThroughputSettings(rollingStartDate, todayAtMidnightUtc, historyDays);
            }

            var startDate = DateTime.SpecifyKind(fixedStartDate ?? rollingStartDate, DateTimeKind.Utc);
            var endDate = DateTime.SpecifyKind(fixedEndDate ?? todayAtMidnightUtc, DateTimeKind.Utc);
            return new ThroughputSettings(startDate, endDate, (endDate - startDate).Days + 1);
        }
    }
}
