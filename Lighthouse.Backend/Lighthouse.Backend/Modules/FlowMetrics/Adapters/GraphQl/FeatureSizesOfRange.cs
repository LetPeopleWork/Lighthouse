namespace Lighthouse.Backend.Modules.FlowMetrics.Adapters.GraphQl
{
    /// <summary>
    /// The sizes asked for over a range. The list and the number left out come from one read, made when the first of them
    /// is asked for.
    /// </summary>
    public sealed class FeatureSizesOfRange(FlowMetricsOfRange range)
    {
        private readonly Lock gate = new();

        private Task<ListedFeatureSizes>? listed;

        public FlowMetricsOfRange Range { get; } = range;

        public Task<ListedFeatureSizes> Listed(Func<Task<ListedFeatureSizes>> read)
        {
            lock (gate)
            {
                return listed ??= read();
            }
        }
    }
}
