using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>A card repository without git: its files are what a test put into it.</summary>
    internal sealed class RepositoryInMemory : ICardRepositoryReader
    {
        private readonly SortedDictionary<string, string> files = new(StringComparer.Ordinal);

        /// <summary>The address of the last read, with its token.</summary>
        public CardRepositoryAddress? AskedAt { get; private set; }

        public RepositoryInMemory Add(string path, string text)
        {
            files[path] = text;
            return this;
        }

        public RepositoryInMemory Remove(string path)
        {
            files.Remove(path);
            return this;
        }

        public Task<CardRepositoryFiles> ReadAsync(CardRepositoryAddress address, string branch, CancellationToken cancellationToken)
        {
            AskedAt = address;
            return Task.FromResult(new CardRepositoryFiles([.. files.Keys], [.. files.Where(file => file.Key.EndsWith(".md", StringComparison.Ordinal)).Select(file => CardTexts.FileAt(file.Key, file.Value))]));
        }
    }
}
