namespace Lighthouse.Backend.Modules.FlowMetrics.Contracts
{
    public sealed record ThroughputView
    {
        private const string FilteredName = "filtered";

        public static readonly ThroughputView Filtered = new(true);

        public static readonly ThroughputView Unfiltered = new(false);

        private ThroughputView(bool isFiltered)
        {
            IsFiltered = isFiltered;
        }

        public bool IsFiltered { get; }

        public static ThroughputView Named(string? view)
        {
            return string.Equals(view, FilteredName, StringComparison.OrdinalIgnoreCase) ? Filtered : Unfiltered;
        }
    }
}
