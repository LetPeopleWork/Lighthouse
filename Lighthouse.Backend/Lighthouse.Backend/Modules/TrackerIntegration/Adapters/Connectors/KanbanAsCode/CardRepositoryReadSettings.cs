namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>How much one read may take, and where it keeps the repository until it is done.</summary>
    public sealed record CardRepositoryReadSettings(TimeSpan LongestTime, long MostBytes, string TemporaryFolder)
    {
        public static CardRepositoryReadSettings Default { get; } = new(TimeSpan.FromSeconds(60), 200_000_000, Path.GetTempPath());
    }
}
