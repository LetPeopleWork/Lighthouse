using System.Collections.Immutable;

namespace Lighthouse.Backend.Modules.Forecasting.Domain
{
    /// <summary>How many items were finished, or created, on each day a forecast draws from, the days in order.</summary>
    public sealed class ForecastSample(IEnumerable<int> countPerDay)
    {
        private readonly ImmutableArray<int> countPerDay = [.. countPerDay];

        public int Days => countPerDay.Length;

        public int DaysWithItems => countPerDay.Count(count => count > 0);

        public int Total => countPerDay.Sum();

        public int CountOnDay(int day) => countPerDay[day];
    }
}
