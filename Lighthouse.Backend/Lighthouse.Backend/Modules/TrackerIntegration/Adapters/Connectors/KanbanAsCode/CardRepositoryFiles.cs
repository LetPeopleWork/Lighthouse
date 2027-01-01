using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>One commit of a card repository: the paths of all its files, and the header of each markdown file.</summary>
    public sealed record CardRepositoryFiles(IReadOnlyList<string> Paths, IReadOnlyList<CardFile> MarkdownFiles);
}
