namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>How much one read may take.</summary>
    /// <param name="LongestTime">For the question which commit is the newest, and once more for the download.</param>
    /// <param name="MostBytes">Everything a read builds in memory, counted together.</param>
    public sealed record CardRepositoryReadSettings(TimeSpan LongestTime, long MostBytes)
    {
        public static CardRepositoryReadSettings Default { get; } = new(TimeSpan.FromSeconds(60), 200_000_000);
    }
}
