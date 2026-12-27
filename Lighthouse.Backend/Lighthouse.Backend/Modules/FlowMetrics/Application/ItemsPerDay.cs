namespace Lighthouse.Backend.Modules.FlowMetrics.Application
{
    /// <summary>The days of a range with the items of each day. An item on several days is listed once and named by its id on each.</summary>
    public sealed record ItemsPerDay
    {
        private ItemsPerDay(IReadOnlyList<FlowItem> items, IReadOnlyList<IReadOnlyList<int>> idsPerDay, int[] blackoutDays)
        {
            Items = items;
            IdsPerDay = idsPerDay;
            BlackoutDays = blackoutDays;
        }

        public IReadOnlyList<FlowItem> Items { get; }

        public IReadOnlyList<IReadOnlyList<int>> IdsPerDay { get; }

        /// <summary>The days that are blackout days, counted from the first day of the range.</summary>
        public int[] BlackoutDays { get; }

        /// <summary>Every item of every day, so an item on two days counts twice.</summary>
        public int Total => IdsPerDay.Sum(day => day.Count);

        public static ItemsPerDay Of(IReadOnlyList<FlowItem> items, IReadOnlyList<IReadOnlyList<int>> idsPerDay, int[] blackoutDays)
            => new(items, idsPerDay, blackoutDays);
    }
}
