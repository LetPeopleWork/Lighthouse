using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Asks for the newest commit of a branch, and downloads its Markdown files when they are not kept from an earlier read.
    /// Everything happens in memory: nothing of a repository is written to disk.
    /// </summary>
    internal sealed class GitCardRepositoryReader(IHttpClientFactory httpClients, CardRepositoryReadSettings settings, RecentReads recentReads, TimeProvider clock) : ICardRepositoryReader
    {
        public const string HttpClientName = "CardRepositories";

        public async Task<CardRepositoryFiles> ReadAsync(CardRepositoryAddress address, string branch, CancellationToken cancellationToken)
        {
            var allowance = new ReadAllowance(settings.MostBytes);
            var newest = await WithinTheTimeLimit(stop => AskForTheNewestCommitAsync(address, branch.Trim(), allowance, stop), cancellationToken);
            return await recentReads.ReadAsync(newest, closing => WithinTheTimeLimit(stop => DownloadAsync(newest, allowance, stop), closing), cancellationToken);
        }

        private async Task<NewestCommit> AskForTheNewestCommitAsync(CardRepositoryAddress address, string branch, ReadAllowance allowance, CancellationToken stop)
        {
            using var http = httpClients.CreateClient(HttpClientName);
            return await NewestCommit.AskAsync(new GitConversation(http, address, allowance), branch, stop);
        }

        private async Task<CardRepositoryFiles> DownloadAsync(NewestCommit newest, ReadAllowance allowance, CancellationToken stop)
        {
            using var http = httpClients.CreateClient(HttpClientName);
            var contents = await new CommitDownload(new GitConversation(http, newest.Address, allowance), newest, allowance).MarkdownFilesAsync(stop);

            List<CardFile> files = [];
            foreach (var (path, content) in contents)
            {
                stop.ThrowIfCancellationRequested();
                var file = CardHeaderReader.Read(RepositoryFile.From(path, content.Length, () => new MemoryStream(content)));
                allowance.TakeAHeader(file.Header);
                files.Add(file);
            }

            return new CardRepositoryFiles(files);
        }

        private async Task<T> WithinTheTimeLimit<T>(Func<CancellationToken, Task<T>> step, CancellationToken cancellationToken)
        {
            using var limit = new CancellationTokenSource(settings.LongestTime, clock);
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
            try
            {
                return await step(stop.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw KanbanAsCodeReadException.TookTooLong(settings.LongestTime);
            }
        }
    }
}
