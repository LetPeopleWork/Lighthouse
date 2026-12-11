namespace Lighthouse.Backend.Models
{
    public class BlackoutPeriod : IEntity
    {
        public BlackoutPeriod()
        {
        }

        public BlackoutPeriod(DateOnly start, DateOnly end, string description)
        {
            EnsureStartIsNotAfterEnd(start, end);

            Start = start;
            End = end;
            Description = description;
        }

        public int Id { get; set; }

        public DateOnly Start { get; set; }

        public DateOnly End { get; set; }

        public string Description { get; set; } = string.Empty;

        public void Become(BlackoutPeriod replacement)
        {
            Start = replacement.Start;
            End = replacement.End;
            Description = replacement.Description;
        }

        private static void EnsureStartIsNotAfterEnd(DateOnly start, DateOnly end)
        {
            if (start > end)
            {
                throw new ArgumentException("Start date must be on or before end date.");
            }
        }
    }
}
