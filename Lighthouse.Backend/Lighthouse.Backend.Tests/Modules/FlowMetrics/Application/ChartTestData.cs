using Lighthouse.Backend.Models;
using Lighthouse.Backend.Tests.TestDoubles;

namespace Lighthouse.Backend.Tests.Modules.FlowMetrics.Application
{
    /// <summary>
    /// Hand-written items of July 2026 for an instance in Zurich.
    /// </summary>
    internal static class ChartTestData
    {
        public static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("Europe/Zurich");

        public static readonly FakeLighthouseClock FirstOfAugust = new(new DateTimeOffset(2026, 8, 1, 9, 0, 0, TimeSpan.Zero), Zurich);

        private static readonly int[] TwoFourTwoFour = [2, 4, 2, 4];

        public static DateTime Day(int july) => new(2026, 7, july, 0, 0, 0, DateTimeKind.Utc);

        public static DateTime Utc(int july, int hour, int minute) => new(2026, 7, july, hour, minute, 0, DateTimeKind.Utc);

        public static WorkItem Item(int id, DateTime started, DateTime closed)
            => new() { Id = id, StateCategory = StateCategories.Done, CreatedDate = started, StartedDate = started, ClosedDate = closed };

        public static List<WorkItem> BaselineItems()
            => [.. TwoFourTwoFour.Select((days, index) => Item(index + 1, started: Utc((5 * index) + 6 - days, 9, 0), closed: Utc((5 * index) + 5, 9, 0)))];

        public static Team UnitWithBaseline(DateTime start, DateTime end) => new()
        {
            Id = 1,
            Name = "Leaf unit",
            DoneItemsCutoffDays = 0,
            ProcessBehaviourChartBaselineStartDate = start,
            ProcessBehaviourChartBaselineEndDate = end,
        };
    }
}
