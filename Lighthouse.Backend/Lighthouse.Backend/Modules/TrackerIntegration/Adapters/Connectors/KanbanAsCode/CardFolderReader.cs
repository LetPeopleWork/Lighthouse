using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Reads cards from a folder on the disk. It only reads: nothing is ever written there.</summary>
    public sealed class CardFolderReader(CardRepositoryReadSettings settings, TimeProvider clock) : ICardFolderReader
    {
        public async Task<FolderAccess> AccessTo(string folder, string allowedFolder, CancellationToken cancellationToken)
        {
            try
            {
                return await WithinTheTimeLimit(_ => AccessNow(folder, allowedFolder), cancellationToken);
            }
            catch (TimeoutException)
            {
                return new FolderAccess.NotReached();
            }
        }

        public async Task<IReadOnlyList<CardFile>> ReadAsync(string folder, CancellationToken cancellationToken)
        {
            var allowance = new ReadAllowance(settings.MostBytes, KanbanAsCodeReadException.FolderTooLarge);
            try
            {
                return await WithinTheTimeLimit(stop => new Reading(allowance, stop).MarkdownFilesIn(folder), cancellationToken);
            }
            catch (TimeoutException)
            {
                throw KanbanAsCodeReadException.FolderTookTooLong();
            }
        }

        private async Task<T> WithinTheTimeLimit<T>(Func<CancellationToken, T> work, CancellationToken cancellationToken)
        {
            using var limit = new CancellationTokenSource(settings.LongestTime, clock);
            using var either = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
            var stop = either.Token;
            try
            {
                // A drive that hangs cannot be interrupted. So the work gets a thread of its own, and nobody waits for it any
                // longer once the time is over.
                return await Task.Factory.StartNew(() => work(stop), stop, TaskCreationOptions.LongRunning, TaskScheduler.Default).WaitAsync(stop);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException();
            }
        }

        private static FolderAccess AccessNow(string folder, string allowedFolder)
        {
            if (LinkBetween(allowedFolder, folder) is { } link)
            {
                return new FolderAccess.BehindALink(link);
            }

            try
            {
                using var entries = Directory.EnumerateFileSystemEntries(folder).GetEnumerator();
                entries.MoveNext();
                return new FolderAccess.Readable();
            }
            catch (Exception failure) when (IsOfTheDisk(failure))
            {
                return AccessAfter(failure, folder);
            }
        }

        /// <summary>The first part of the path below the allowed folder that is a link. The allowed folder itself may be one.</summary>
        private static string? LinkBetween(string allowedFolder, string folder)
        {
            var below = Path.GetRelativePath(allowedFolder, folder).Split(Path.DirectorySeparatorChar).Where(part => part != ".").ToArray();
            return Enumerable.Range(1, below.Length)
                .Select(parts => Path.Combine([allowedFolder, .. below[..parts]]))
                .FirstOrDefault(path => IsALink(new DirectoryInfo(path)));
        }

        // Windows marks other files as special too, such as those of OneDrive. Only a link has a target.
        private static bool IsALink(FileSystemInfo entry) => entry.LinkTarget is not null;

        private static bool IsOfTheDisk(Exception failure) => failure is IOException or UnauthorizedAccessException;

        private static FolderAccess AccessAfter(Exception failure, string folder) => failure switch
        {
            UnauthorizedAccessException => new FolderAccess.NoRight(),
            DirectoryNotFoundException => new FolderAccess.NotThere(),
            _ when File.Exists(folder) => new FolderAccess.NotThere(),
            _ => new FolderAccess.NotReached(),
        };

        /// <summary>One walk through a folder and everything below it.</summary>
        private sealed class Reading(ReadAllowance allowance, CancellationToken stop)
        {
            private const string FolderOfGit = ".git";

            private readonly List<CardFile> files = [];

            private readonly Stack<(DirectoryInfo Folder, string Path)> folders = [];

            public IReadOnlyList<CardFile> MarkdownFilesIn(string root)
            {
                folders.Push((new DirectoryInfo(root), string.Empty));
                while (folders.TryPop(out var next))
                {
                    WalkOver(next.Folder, next.Path);
                }

                return [.. files.OrderBy(file => file.Path, StringComparer.Ordinal)];
            }

            // Cards in a folder that cannot be listed would look deleted, so the whole read ends there.
            private void WalkOver(DirectoryInfo folder, string path)
            {
                try
                {
                    foreach (var entry in folder.EnumerateFileSystemInfos())
                    {
                        stop.ThrowIfCancellationRequested();
                        allowance.TakeAPath(path.Length + entry.Name.Length);
                        Take(entry, path + entry.Name);
                    }
                }
                catch (Exception failure) when (IsOfTheDisk(failure))
                {
                    throw KanbanAsCodeReadException.FolderRefused(AllowedCardFolders.ReasonFor(AccessAfter(failure, folder.FullName), folder.FullName));
                }
            }

            private void Take(FileSystemInfo entry, string path)
            {
                if (entry is DirectoryInfo folder)
                {
                    TakeFolder(folder, path);
                    return;
                }

                if (path.EndsWith(CardFile.Extension, StringComparison.Ordinal) && FileAt(entry, path) is { } found)
                {
                    var file = CardHeaderReader.Read(found);
                    allowance.TakeAHeader(file.Header);
                    files.Add(file);
                }
            }

            private void TakeFolder(DirectoryInfo folder, string path)
            {
                if (folder.Name != FolderOfGit && !IsALink(folder))
                {
                    folders.Push((folder, $"{path}/"));
                }
            }

            /// <summary>Null when the file is gone by now. Any other trouble is a reason, because the card is still there.</summary>
            private static RepositoryFile? FileAt(FileSystemInfo entry, string path)
            {
                if (IsALink(entry))
                {
                    return new RepositoryFile.WithoutText(path, "a link, which Lighthouse does not follow");
                }

                try
                {
                    // Whoever opens a pipe waits until somebody writes into it. Its length is 0, and an empty file need not be opened.
                    if (new FileInfo(entry.FullName).Length == 0)
                    {
                        return RepositoryFile.From(path, 0, () => Stream.Null);
                    }

                    // Others may go on writing and deleting the file while it is open here.
                    using var content = new FileStream(entry.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    return RepositoryFile.From(path, content.Length, () => content);
                }
                catch (Exception failure) when (failure is FileNotFoundException or DirectoryNotFoundException)
                {
                    return null;
                }
                catch (Exception failure) when (IsOfTheDisk(failure))
                {
                    return new RepositoryFile.WithoutText(path, "Lighthouse could not open it");
                }
            }
        }
    }
}
