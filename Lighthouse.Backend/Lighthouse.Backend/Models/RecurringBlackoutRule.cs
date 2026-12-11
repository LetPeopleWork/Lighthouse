namespace Lighthouse.Backend.Models
{
    public class RecurringBlackoutRule : IEntity
    {
        public RecurringBlackoutRule()
        {
        }

        public RecurringBlackoutRule(IEnumerable<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end, string description)
        {
            var days = weekdays.ToList();
            EnsureRecurrenceAdvances(days, intervalWeeks, start, end);

            Weekdays = days;
            IntervalWeeks = intervalWeeks;
            Start = start;
            End = end;
            Description = description;
        }

        public int Id { get; set; }

        public List<DayOfWeek> Weekdays { get; set; } = [];

        public int IntervalWeeks { get; set; } = 1;

        public DateOnly Start { get; set; }

        public DateOnly? End { get; set; }

        public string Description { get; set; } = string.Empty;

        public void Become(RecurringBlackoutRule replacement)
        {
            Weekdays = [.. replacement.Weekdays];
            IntervalWeeks = replacement.IntervalWeeks;
            Start = replacement.Start;
            End = replacement.End;
            Description = replacement.Description;
        }

        private static void EnsureRecurrenceAdvances(List<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end)
        {
            if (weekdays.Count == 0)
            {
                throw new ArgumentException("Select at least one weekday for the rule to repeat on.");
            }

            if (intervalWeeks < 1)
            {
                throw new ArgumentException("Repeat interval must be at least 1 week.");
            }

            if (end is not null && end < start)
            {
                throw new ArgumentException("End date must be on or after the start date.");
            }
        }
    }
}
