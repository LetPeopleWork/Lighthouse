namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>One commit of a card repository: the paths of all its files, and what is in the markdown files.</summary>
    public sealed record CardRepositoryFiles(IReadOnlyList<string> Paths, IReadOnlyList<RepositoryFile> MarkdownFiles);
}
