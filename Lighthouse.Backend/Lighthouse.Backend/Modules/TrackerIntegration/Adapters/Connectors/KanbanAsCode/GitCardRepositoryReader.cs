using LibGit2Sharp;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>
    /// Fetches one branch into a temporary folder and reads the files from the commit, never from disk, so nothing in a
    /// repository can point at a file of the server.
    /// </summary>
    public sealed class GitCardRepositoryReader(IHttpClientFactory httpClients, CardRepositoryReadSettings settings, ILogger<GitCardRepositoryReader> logger) : ICardRepositoryReader
    {
        public const string HttpClientName = "CardRepositories";

        private const string LocalBranch = "refs/heads/cards";

        private const string BranchPrefix = "refs/heads/";

        public async Task<CardRepositoryFiles> ReadAsync(CardRepositoryAddress address, string branch, CancellationToken cancellationToken)
        {
            using var deadline = new CancellationTokenSource(settings.LongestTime);
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
            try
            {
                // The git library only works synchronously, so the read gets a thread of its own instead of one of the pool.
                return await Task.Factory.StartNew(() => Read(address, branch.Trim(), stop.Token), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw KanbanAsCodeReadException.TookTooLong(settings.LongestTime);
            }
        }

        private CardRepositoryFiles Read(CardRepositoryAddress address, string branch, CancellationToken stop)
        {
            var folder = ANewFolder();
            using var http = httpClients.CreateClient(HttpClientName);
            var conversation = new GitConversation(http, address, settings.MostBytes, stop);
            try
            {
                using var repository = new Repository(Repository.Init(folder, isBare: true));
                Fetch(repository, conversation, branch, stop);
                var commit = repository.Branches[LocalBranch]?.Tip;
                return FilesIn(commit ?? throw NothingOn(branch), stop);
            }
            catch (LibGit2SharpException failure)
            {
                stop.ThrowIfCancellationRequested();
                throw conversation.EndedBecause ?? ReasonFor(failure);
            }
            finally
            {
                Delete(folder);
            }
        }

        private string ANewFolder()
        {
            try
            {
                return Directory.CreateDirectory(Path.Combine(settings.TemporaryFolder, $"lighthouse-cards-{Guid.NewGuid():N}")).FullName;
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                logger.LogError(failure, "Lighthouse could not create a folder in {Folder}, where it keeps a card repository while reading it.", settings.TemporaryFolder);
                throw KanbanAsCodeReadException.NoTemporaryFolder();
            }
        }

        private static void Fetch(Repository repository, GitConversation conversation, string branch, CancellationToken stop)
        {
            var source = branch.Length == 0 ? "HEAD" : $"{BranchPrefix}{branch}";
            if (branch.Length > 0 && !Reference.IsValidName(source))
            {
                throw NothingOn(branch);
            }

            using var line = GitOverHttp.Open(conversation);
            var remote = repository.Network.Remotes.Add("origin", line.Address);
            var options = new FetchOptions { TagFetchMode = TagFetchMode.None, OnTransferProgress = _ => !stop.IsCancellationRequested };
            Commands.Fetch(repository, remote.Name, [$"+{source}:{LocalBranch}"], options, logMessage: null);
        }

        private static KanbanAsCodeReadException ReasonFor(LibGit2SharpException failure)
            => failure.Message.Contains("sha256", StringComparison.OrdinalIgnoreCase)
                ? KanbanAsCodeReadException.NewerFormat()
                : KanbanAsCodeReadException.NotUnderstood();

        private static KanbanAsCodeReadException NothingOn(string branch)
            => branch.Length == 0 ? KanbanAsCodeReadException.NoCommit() : KanbanAsCodeReadException.NoSuchBranch(branch);

        // A small repository can hold the same folder thousands of times, so what is read counts against the limit as well.
        private CardRepositoryFiles FilesIn(Commit commit, CancellationToken stop)
        {
            List<string> paths = [];
            List<CardFile> markdownFiles = [];
            long bytes = 0;
            Stack<(string Path, Tree Tree)> folders = new([(string.Empty, commit.Tree)]);
            while (folders.TryPop(out var folder))
            {
                foreach (var entry in folder.Tree)
                {
                    stop.ThrowIfCancellationRequested();
                    var path = $"{folder.Path}{entry.Name}";
                    bytes += path.Length;
                    switch (entry.Target)
                    {
                        case Tree tree:
                            folders.Push(($"{path}/", tree));
                            break;
                        case Blob blob:
                            paths.Add(path);
                            if (path.EndsWith(CardFile.Extension, StringComparison.Ordinal))
                            {
                                bytes += Math.Min(blob.Size, RepositoryFile.LargestInBytes);
                                markdownFiles.Add(CardHeaderReader.Read(RepositoryFile.From(path, blob.Size, blob.GetContentStream)));
                            }

                            break;
                    }

                    if (bytes > settings.MostBytes)
                    {
                        throw KanbanAsCodeReadException.TooLarge(settings.MostBytes);
                    }
                }
            }

            return new CardRepositoryFiles(paths, markdownFiles);
        }

        private void Delete(string folder)
        {
            try
            {
                // Git writes its objects read-only, and Windows deletes no read-only file.
                foreach (var file in new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories).Where(file => file.IsReadOnly))
                {
                    file.IsReadOnly = false;
                }

                Directory.Delete(folder, recursive: true);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(failure, "The temporary folder {Folder} of a card repository could not be deleted. It can be deleted by hand.", folder);
            }
        }
    }
}
