namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>How much one read may take, and how much is kept of it for the next one.</summary>
    /// <param name="LongestTime">For the question which commit is the newest, and once more for the download.</param>
    /// <param name="MostBytes">Everything a read builds in memory, counted together.</param>
    /// <param name="KeptFor">How long a read is kept after its last use.</param>
    /// <param name="MostBytesKept">All kept reads together.</param>
    public sealed record CardRepositoryReadSettings(TimeSpan LongestTime, long MostBytes, TimeSpan KeptFor, long MostBytesKept)
    {
        public static CardRepositoryReadSettings Default { get; } = new(TimeSpan.FromSeconds(60), 200_000_000, TimeSpan.FromMinutes(10), 50_000_000);
    }
}
