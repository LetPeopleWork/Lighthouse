using System.Collections.Immutable;
using Lighthouse.Backend.Models;

namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    /// <summary>
    /// The items finished on each day of a window, the days in order. Many callers share one cached throughput, so
    /// nothing about it can be changed; keeping items or leaving out days answers another one.
    /// </summary>
    public sealed class Throughput : IEquatable<Throughput>
    {
        public Throughput(IReadOnlyList<IReadOnlyList<WorkItemBase>> itemsPerDay)
        {
            ItemsPerDay = itemsPerDay.Select(IReadOnlyList<WorkItemBase> (items) => items.ToImmutableArray()).ToImmutableArray();
        }

        public IReadOnlyList<IReadOnlyList<WorkItemBase>> ItemsPerDay { get; }

        public int History => ItemsPerDay.Count;

        public int DaysWithThroughput => ItemsPerDay.Count(items => items.Count > 0);

        public int Total => CountPerDay.Sum();

        public IEnumerable<int> CountPerDay => ItemsPerDay.Select(items => items.Count);

        public int GetCountOnDay(int day) => ItemsPerDay[day].Count;

        public Throughput Keeping(IEnumerable<WorkItemBase> items)
        {
            var kept = items.Select(item => item.Id).ToHashSet();

            return new Throughput([.. ItemsPerDay.Select(day => day.Where(item => kept.Contains(item.Id)).ToList())]);
        }

        /// <param name="days">The positions in this window of the days to leave out, counted from 0.</param>
        public Throughput WithoutDays(IEnumerable<int> days)
        {
            var leftOut = days.ToHashSet();

            return new Throughput([.. ItemsPerDay.Where((_, day) => !leftOut.Contains(day))]);
        }

        public bool Equals(Throughput? other)
            => other is not null
                && History == other.History
                && ItemsPerDay.Zip(other.ItemsPerDay).All(day => IdsOf(day.First).SequenceEqual(IdsOf(day.Second)));

        public override bool Equals(object? obj) => Equals(obj as Throughput);

        public override int GetHashCode()
        {
            var hash = new HashCode();

            foreach (var items in ItemsPerDay)
            {
                hash.Add(items.Count);

                foreach (var id in IdsOf(items))
                {
                    hash.Add(id);
                }
            }

            return hash.ToHashCode();
        }

        private static IOrderedEnumerable<int> IdsOf(IReadOnlyList<WorkItemBase> items) => items.Select(item => item.Id).Order();
    }
}
