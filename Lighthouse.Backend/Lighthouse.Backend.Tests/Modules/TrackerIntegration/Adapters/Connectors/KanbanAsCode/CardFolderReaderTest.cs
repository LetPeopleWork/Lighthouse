using System.Collections.Concurrent;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>The files of a real folder. What cannot be read must never look like a file that is not there.</summary>
    [TestFixture]
    public class CardFolderReaderTest
    {
        private const string AText = "---\nid: LH1-1\n---\n";

        private FolderOnDisk disk = null!;

        [SetUp]
        public void SetUp() => disk = new FolderOnDisk();

        [TearDown]
        public void TearDown() => disk.Dispose();

        [Test]
        public async Task EveryMarkdownFileInTheFolderAndBelowIt_IsReadWithItsPathFromThere()
        {
            disk.Write("workflow.md", AText)
                .Write("features/cards/LH1-1.md", AText)
                .Write(".notes/.draft.md", AText)
                .Write("features/cards/LH1-1.txt", AText)
                .Write(".git/description.md", AText);

            var files = await Reader().ReadAsync(disk.At(), CancellationToken.None);

            Assert.That(files.Select(file => (file.Path, file.Header.GetType())), Is.EquivalentTo(new[]
            {
                ("workflow.md", typeof(CardHeader.Readable)),
                ("features/cards/LH1-1.md", typeof(CardHeader.Readable)),
                (".notes/.draft.md", typeof(CardHeader.Readable)),
            }));
        }

        private static IEnumerable<TestCaseData> FilesThatCannotBeRead()
        {
            yield return new TestCaseData((Action<FolderOnDisk>)(folder => folder.AddLink("repos/cards/LH1-2.md", "outside/LH1-9.md"))).SetArgDisplayNames("a link to a file");
            yield return new TestCaseData((Action<FolderOnDisk>)(folder => folder.Write("repos/cards/LH1-2.md", AText).MakeUnopenable("repos/cards/LH1-2.md"))).SetArgDisplayNames("a file nobody can open");
            yield return new TestCaseData((Action<FolderOnDisk>)(folder => folder.Write("repos/cards/LH1-2.md", AText + new string('x', RepositoryFile.LargestInBytes)))).SetArgDisplayNames("a file over 1 MB");
        }

        [TestCaseSource(nameof(FilesThatCannotBeRead))]
        public async Task AFileThatCannotBeRead_IsThereWithoutAHeader(Action<FolderOnDisk> with)
        {
            disk.Write("outside/LH1-9.md", AText).Write("repos/cards/LH1-1.md", AText);
            with(disk);

            var files = await Reader().ReadAsync(disk.At("repos"), CancellationToken.None);

            Assert.That(files.Select(file => (file.Path, file.Header.GetType())), Is.EquivalentTo(new[]
            {
                ("cards/LH1-1.md", typeof(CardHeader.Readable)),
                ("cards/LH1-2.md", typeof(CardHeader.Unreadable)),
            }));
        }

        [Test]
        public async Task ALinkedFolder_IsNotFollowed()
        {
            disk.Write("outside/LH1-9.md", AText).Write("repos/cards/LH1-1.md", AText).AddLink("repos/more", "outside");

            var files = await Reader().ReadAsync(disk.At("repos"), CancellationToken.None);

            Assert.That(files.Select(file => file.Path), Is.EqualTo((string[])["cards/LH1-1.md"]));
        }

        /// <summary>Files are deleted while the folder is read, so some are gone between the listing and the reading.</summary>
        [Test]
        public async Task AFileThatIsDeletedDuringTheRead_IsNotThereRatherThanUnreadable()
        {
            var doomed = Enumerable.Range(0, 300).Select(number => $"cards/LH1-{number}.md").ToArray();
            disk.Write("cards/stays.md", AText);
            var found = new ConcurrentBag<CardFile>();

            for (var round = 0; round < 5; round++)
            {
                foreach (var path in doomed)
                {
                    disk.Write(path, AText);
                }

                var reading = Task.Run(async () =>
                {
                    foreach (var file in await Reader().ReadAsync(disk.At(), CancellationToken.None))
                    {
                        found.Add(file);
                    }
                });
                foreach (var path in doomed)
                {
                    disk.Delete(path);
                }

                await reading;
            }

            using var _ = Assert.EnterMultipleScope();
            Assert.That(found.Count(file => file.Path == "cards/stays.md"), Is.EqualTo(5));
            Assert.That(found.Where(file => file.Header is not CardHeader.Readable), Is.Empty);
        }

        [Test]
        public void AFolderBelowThatCannotBeListed_EndsTheReadAndIsNamed()
        {
            disk.Write("workflow.md", AText).Write("cards/LH1-1.md", AText).TakeTheRightAway("cards");

            Assert.That(
                () => Reader().ReadAsync(disk.At(), CancellationToken.None),
                Throws.InstanceOf<WorkTrackingReadException>().With.Message.EqualTo($"Lighthouse has no right to read the folder '{disk.At("cards")}'."));
        }

        [Test]
        public void AFolderThatNeedsTooMuchMemory_IsNotReadToItsEnd()
        {
            disk.Write("cards/LH1-1.md", AText);

            Assert.That(
                () => Reader(CardRepositoryReadSettings.Default with { MostBytes = 10 }).ReadAsync(disk.At(), CancellationToken.None),
                Throws.InstanceOf<WorkTrackingReadException>().With.Message.EqualTo("Reading the folder needs too much memory, so Lighthouse stopped. Choose the folder that holds only the cards."));
        }

        [Test]
        public void AFolderThatTakesTooLong_IsGivenUp()
        {
            disk.Write("cards/LH1-1.md", AText);

            Assert.That(
                () => Reader(CardRepositoryReadSettings.Default with { LongestTime = TimeSpan.Zero }).ReadAsync(disk.At(), CancellationToken.None),
                Throws.InstanceOf<WorkTrackingReadException>().With.Message.EqualTo("Reading the folder took too long, so Lighthouse stopped. Choose the folder that holds only the cards."));
        }

        [Test]
        public void ARefreshThatIsStopped_IsNoReadThatTookTooLong()
        {
            disk.Write("cards/LH1-1.md", AText);

            Assert.That(() => Reader().ReadAsync(disk.At(), new CancellationToken(canceled: true)), Throws.InstanceOf<OperationCanceledException>());
        }

        [Test]
        public async Task OnlyALinkBelowTheAllowedFolder_IsInTheWay()
        {
            disk.Write("real/repos/backlog/workflow.md", AText).AddLink("home", "real");

            var access = await Reader().AccessTo(disk.At("home/repos/backlog"), disk.At("home/repos"), CancellationToken.None);

            Assert.That(access, Is.EqualTo(new FolderAccess.Readable()));
        }

        [Test]
        public async Task AFileInPlaceOfTheFolder_IsNoFolder()
        {
            disk.Write("repos", "Not a folder.");

            var access = await Reader().AccessTo(disk.At("repos"), disk.At("repos"), CancellationToken.None);

            Assert.That(access, Is.EqualTo(new FolderAccess.NotThere()));
        }

        private static CardFolderReader Reader(CardRepositoryReadSettings? settings = null) => new(settings ?? CardRepositoryReadSettings.Default, TimeProvider.System);
    }

    /// <summary>
    /// A throwaway folder on the real disk. Paths inside it are written with <c>/</c>. A test that needs a link, or a folder
    /// without the right to read it, is skipped where the system does not allow that.
    /// </summary>
    public sealed class FolderOnDisk : IDisposable
    {
        private readonly string root = Directory.CreateTempSubdirectory("lighthouse-cards-").FullName;

        private readonly List<Action> undo = [];

        private readonly List<FileStream> held = [];

        /// <summary>The full path of a file or folder in it, or of the folder itself.</summary>
        public string At(string path = "") => path.Length == 0 ? root : Path.Combine([root, .. path.Split('/')]);

        public FolderOnDisk Write(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(At(path))!);
            File.WriteAllText(At(path), text.ReplaceLineEndings("\n"));
            return this;
        }

        public FolderOnDisk Delete(string path)
        {
            if (Directory.Exists(At(path)))
            {
                Directory.Delete(At(path), recursive: true);
            }
            else
            {
                File.Delete(At(path));
            }

            return this;
        }

        /// <returns>The full path of the new link.</returns>
        public string AddLink(string path, string target)
        {
            try
            {
                _ = Directory.Exists(At(target))
                    ? Directory.CreateSymbolicLink(At(path), At(target))
                    : File.CreateSymbolicLink(At(path), At(target));
            }
            catch (Exception exception) when (OperatingSystem.IsWindows() && exception is IOException or UnauthorizedAccessException)
            {
                Assert.Ignore($"This account may not create a link here: {exception.Message}");
            }

            return At(path);
        }

        /// <returns>The full path of the folder that can no longer be listed.</returns>
        public string TakeTheRightAway(string path)
        {
            if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
            {
                Assert.Ignore("The right to read a folder can be taken away only on Linux and macOS, and not from root.");
                return At(path);
            }

            var before = File.GetUnixFileMode(At(path));
            undo.Add(() => GiveBack(At(path), before));
            File.SetUnixFileMode(At(path), UnixFileMode.None);
            return At(path);
        }

        /// <summary>Another program holds the file on Windows; elsewhere the right to read it is gone.</summary>
        public void MakeUnopenable(string path)
        {
            if (OperatingSystem.IsWindows())
            {
                held.Add(new FileStream(At(path), FileMode.Open, FileAccess.ReadWrite, FileShare.None));
                return;
            }

            TakeTheRightAway(path);
        }

        /// <summary>Every file with its bytes and every folder, each with the time of its last change.</summary>
        public string[] Everything()
            => [.. new DirectoryInfo(root).EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
                .OrderBy(entry => entry.FullName, StringComparer.Ordinal)
                .Select(entry => $"{entry.FullName} {entry.LastWriteTimeUtc.Ticks} {(entry is FileInfo ? Convert.ToBase64String(File.ReadAllBytes(entry.FullName)) : "folder")}")];

        public void Dispose()
        {
            undo.ForEach(step => step());
            held.ForEach(file => file.Dispose());
            Directory.Delete(root, recursive: true);
        }

        private static void GiveBack(string path, UnixFileMode mode)
        {
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, mode);
            }
        }
    }
}
