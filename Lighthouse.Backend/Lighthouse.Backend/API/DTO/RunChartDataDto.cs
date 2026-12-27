using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Application;

namespace Lighthouse.Backend.API.DTO
{
    /// <summary>
    /// Bug #5857: the run chart endpoints used to serialise the persistence entity straight onto the
    /// wire. So when Cycle Time and Work Item Age became methods taking a time zone, both fields
    /// silently disappeared from every response and the Work Item dialog rendered blank cells. This
    /// is the boundary type; its shape mirrors <see cref="RunChartData"/> so the frontend keeps
    /// deserialising it unchanged.
    /// </summary>
    /// <typeparam name="TWorkItem">
    /// The item type this chart's buckets hold. It is a type parameter rather than a common base
    /// because a JSON writer emits a collection element by the type the collection declares, so a
    /// bucket declared as the base type would drop everything a richer item adds.
    /// </typeparam>
    public class RunChartDataDto<TWorkItem> where TWorkItem : RunChartWorkItemDto
    {
        public RunChartDataDto(Dictionary<int, List<TWorkItem>> workItemsPerUnitOfTime, int[] blackoutDayIndices)
        {
            WorkItemsPerUnitOfTime = workItemsPerUnitOfTime;
            BlackoutDayIndices = blackoutDayIndices;
        }

        public Dictionary<int, List<TWorkItem>> WorkItemsPerUnitOfTime { get; }

        public int History => WorkItemsPerUnitOfTime.Count;

        public int Total => WorkItemsPerUnitOfTime.Values.Sum(items => items.Count);

        public int[] BlackoutDayIndices { get; }

        public static RunChartDataDto<TWorkItem> Of(IEnumerable<IReadOnlyList<WorkItemBase>> itemsPerDay, IEnumerable<FlowItem> rows, int[] blackoutDayIndices, Func<FlowItem, TWorkItem> toDto)
        {
            var dtoOfItem = rows.ToDictionary(row => row.Id, toDto);
            var itemsPerUnitOfTime = itemsPerDay
                .Select((items, day) => (day, items))
                .ToDictionary(bucket => bucket.day, bucket => bucket.items.Select(item => dtoOfItem[item.Id]).ToList());

            return new RunChartDataDto<TWorkItem>(itemsPerUnitOfTime, blackoutDayIndices);
        }
    }
}
