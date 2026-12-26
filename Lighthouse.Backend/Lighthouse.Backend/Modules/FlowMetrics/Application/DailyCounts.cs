using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;
using Lighthouse.Backend.Platform.Host;

namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>
    /// What happened on which day. A day is a day of the instance, in its time zone.
    /// </summary>
    public class DailyCounts(ILighthouseClock clock)
    {
        public Throughput GenerateThroughput(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            var itemsByDay = GenerateRunChartByDay(startDate, endDate, items, GetClosedIndexForItem);

            return new Throughput([.. Enumerable.Range(0, itemsByDay.Count).Select(day => itemsByDay[day])]);
        }

        public Dictionary<int, List<WorkItemBase>> GenerateCreationRunChart(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            return GenerateRunChartByDay(startDate, endDate, items, GetCreatedIndexForItem);
        }

        public Dictionary<int, List<WorkItemBase>> GenerateStartedRunChart(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            return GenerateRunChartByDay(startDate, endDate, items, GetStartedIndexForItem);
        }

        private static Dictionary<int, List<WorkItemBase>> GenerateRunChartByDay(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items, Func<DateTime, WorkItemBase, int> getDayIndex)
        {
            var totalDays = (endDate - startDate).Days + 1;

            var runChartData = InitializeRunChartDictionary(totalDays);

            foreach (var item in items)
            {
                var dayIndex = getDayIndex(startDate, item);
                if (dayIndex >= 0 && dayIndex < totalDays)
                {
                    runChartData[dayIndex].Add(item);
                }
            }

            return runChartData;
        }

        public (int[] Values, int[][] WorkItemIdsPerDay) GenerateTotalWorkItemAgeByDay(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            var totalDays = (endDate - startDate).Days + 1;
            var values = new int[totalDays];
            var workItemIdsPerDay = new int[totalDays][];

            for (var index = 0; index < totalDays; index++)
            {
                var currentDate = startDate.AddDays(index);
                var itemsInProgressOnDay = items.Where(i => WasItemProgressOnDay(currentDate, i)).ToList();

                var currentDay = DateOnly.FromDateTime(currentDate);
                var totalAge = itemsInProgressOnDay.Sum(item => AgeInDaysOn(currentDay, item.StartedDate ?? item.CreatedDate));

                values[index] = totalAge;
                workItemIdsPerDay[index] = itemsInProgressOnDay.Select(i => i.Id).ToArray();
            }

            return (values, workItemIdsPerDay);
        }

        public Dictionary<int, List<WorkItemBase>> GenerateWorkInProgressByDay(DateTime startDate, DateTime endDate, IEnumerable<WorkItemBase> items)
        {
            var totalDays = (endDate - startDate).Days + 1;
            var runChartData = InitializeRunChartDictionary(totalDays);

            for (var index = 0; index < totalDays; index++)
            {
                var currentDate = startDate.AddDays(index);
                var itemsInProgressOnDay = items.Where(i => WasItemProgressOnDay(currentDate, i));

                runChartData[index].AddRange(itemsInProgressOnDay);
            }

            return runChartData;
        }

        public IEnumerable<TItem> ClosedInDateRange<TItem>(IEnumerable<TItem> items, DateTime startDate, DateTime endDate) where TItem : WorkItemBase
        {
            var firstDay = DateOnly.FromDateTime(startDate);
            var lastDay = DateOnly.FromDateTime(endDate);

            return items.Where(item => WasClosedBetween(item, firstDay, lastDay));
        }

        /// <summary>The items that had started by the end of a day, whether they were closed since or not.</summary>
        public IEnumerable<TItem> StartedBy<TItem>(IEnumerable<TItem> items, DateTime lastDay) where TItem : WorkItemBase
        {
            var day = DateOnly.FromDateTime(lastDay);

            return items.Where(item => HadStartedBy(day, item));
        }

        // The stored close instant is reduced to a day once, in the instance's time zone, and compared
        // against day bounds the caller already reduced, so a late-evening close lands on its local day.
        public bool WasClosedBetween(WorkItemBase item, DateOnly firstDay, DateOnly lastDay)
            => item.ClosedDate.HasValue && FallsOnDayBetween(item.ClosedDate.Value, firstDay, lastDay);

        public bool FallsOnDayBetween(DateTime instant, DateOnly firstDay, DateOnly lastDay)
        {
            var day = clock.ToInstanceDay(instant);

            return day >= firstDay && day <= lastDay;
        }

        private int GetClosedIndexForItem(DateTime startDate, WorkItemBase item)
        {
            return GetDateIndexBasedOnStartDate(startDate, item.ClosedDate);
        }

        private int GetCreatedIndexForItem(DateTime startDate, WorkItemBase item)
        {
            return GetDateIndexBasedOnStartDate(startDate, item.CreatedDate);
        }

        private int GetStartedIndexForItem(DateTime startDate, WorkItemBase item)
        {
            return GetDateIndexBasedOnStartDate(startDate, item.StartedDate);
        }

        private int GetDateIndexBasedOnStartDate(DateTime startDate, DateTime? date)
        {
            if (!date.HasValue)
            {
                return -1;
            }

            return clock.ToInstanceDay(date.Value).DayNumber - DateOnly.FromDateTime(startDate).DayNumber;
        }

        private int AgeInDaysOn(DateOnly day, DateTime? startedAt)
        {
            if (!startedAt.HasValue)
            {
                return 1;
            }

            return day.DayNumber - clock.ToInstanceDay(startedAt.Value).DayNumber + 1;
        }

        private bool WasItemProgressOnDay(DateTime day, WorkItemBase item)
        {
            if (!item.ClosedDate.HasValue && item.StateCategory == StateCategories.Done)
            {
                return false;
            }

            var instanceDay = DateOnly.FromDateTime(day);
            var wasClosedOnOrAfterDay = !item.ClosedDate.HasValue || clock.ToInstanceDay(item.ClosedDate.Value) > instanceDay;

            return HadStartedBy(instanceDay, item) && wasClosedOnOrAfterDay;
        }

        private bool HadStartedBy(DateOnly day, WorkItemBase item)
            => (item.StartedDate ?? item.CreatedDate) is { } startedDate && clock.ToInstanceDay(startedDate) <= day;

        private static Dictionary<int, List<WorkItemBase>> InitializeRunChartDictionary(int totalDays)
        {
            var runChartData = new Dictionary<int, List<WorkItemBase>>();

            for (var index = 0; index < totalDays; index++)
            {
                runChartData[index] = new List<WorkItemBase>();
            }

            return runChartData;
        }
    }
}
