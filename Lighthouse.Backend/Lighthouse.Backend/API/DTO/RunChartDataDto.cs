using Lighthouse.Backend.Models;
using Lighthouse.Backend.Models.Metrics;
using Lighthouse.Backend.Modules.FlowMetrics.Contracts;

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

        public static RunChartDataDto<TWorkItem> From(RunChartData runChartData, Func<WorkItemBase, bool> isBlocked, Func<WorkItemBase, bool, TWorkItem> toDto)
            => OfDays(runChartData.WorkItemsPerUnitOfTime.Select(bucket => (bucket.Key, bucket.Value.AsEnumerable())), runChartData.BlackoutDayIndices, isBlocked, toDto);

        public static RunChartDataDto<TWorkItem> From(Throughput throughput, int[] blackoutDayIndices, Func<WorkItemBase, bool> isBlocked, Func<WorkItemBase, bool, TWorkItem> toDto)
            => OfDays(throughput.ItemsPerDay.Select((items, day) => (day, items.AsEnumerable())), blackoutDayIndices, isBlocked, toDto);

        private static RunChartDataDto<TWorkItem> OfDays(IEnumerable<(int Day, IEnumerable<WorkItemBase> Items)> days, int[] blackoutDayIndices, Func<WorkItemBase, bool> isBlocked, Func<WorkItemBase, bool, TWorkItem> toDto)
        {
            // The same item occupies one bucket per day it was in progress, and answering "is it
            // blocked" means evaluating the owner's whole rule set, so a wide range would ask the
            // same question hundreds of times over.
            var blockedByItemId = new Dictionary<int, bool>();

            bool IsItemBlocked(WorkItemBase item)
            {
                if (!blockedByItemId.TryGetValue(item.Id, out var blocked))
                {
                    blocked = isBlocked(item);
                    blockedByItemId[item.Id] = blocked;
                }

                return blocked;
            }

            var itemsPerUnitOfTime = days.ToDictionary(
                bucket => bucket.Day,
                bucket => bucket.Items.Select(item => toDto(item, IsItemBlocked(item))).ToList());

            return new RunChartDataDto<TWorkItem>(itemsPerUnitOfTime, blackoutDayIndices);
        }
    }
}
