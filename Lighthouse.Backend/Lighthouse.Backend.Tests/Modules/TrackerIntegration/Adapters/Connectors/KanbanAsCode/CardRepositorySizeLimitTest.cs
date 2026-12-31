using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Tests.Acceptance.KanbanAsCode;
using Microsoft.Extensions.DependencyInjection;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>What a read counts besides the download: every path, and the text of every markdown file up to the size one may have.</summary>
    [TestFixture]
    public class CardRepositorySizeLimitTest
    {
        private static readonly string[] Paths = ["cards", "cards/LH1-1.md", "cards/LH1-2.md", "large.md", "notes.txt"];

        private static readonly int AllOfIt = Paths.Sum(path => path.Length) + "one".Length + "two".Length + RepositoryFile.LargestInBytes;

        [TestCase(0, true)]
        [TestCase(-1, false)]
        public async Task ManySmallFilesAndALargeOne_AreReadUpToExactlyTheLimit(int moreThanAllOfIt, bool isRead)
        {
            using var repositories = GitHost.Start();
            var repository = repositories.Add("backlog")
                .Commit("cards/LH1-1.md", "one")
                .Commit("cards/LH1-2.md", "two")
                .Commit("large.md", new string('x', RepositoryFile.LargestInBytes + 5_000))
                .Commit("notes.txt", "Not counted, because nobody reads it.");
            await using var provider = new ServiceCollection()
                .AddLogging()
                .AddCardRepositoryReader()
                .AddSingleton(CardRepositoryReadSettings.Default with { MostBytes = AllOfIt + moreThanAllOfIt })
                .BuildServiceProvider();

            var reading = provider.GetRequiredService<ICardRepositoryReader>().ReadAsync(CardRepositoryAddress.From(repository.Address, token: null), branch: string.Empty, CancellationToken.None);

            Assert.That(await RefusalOf(reading), isRead ? Is.Null : Does.StartWith("The repository is larger than 1 MB"));
        }

        private static async Task<string?> RefusalOf(Task reading)
        {
            try
            {
                await reading;
                return null;
            }
            catch (KanbanAsCodeReadException refusal)
            {
                return refusal.Message;
            }
        }
    }
}
