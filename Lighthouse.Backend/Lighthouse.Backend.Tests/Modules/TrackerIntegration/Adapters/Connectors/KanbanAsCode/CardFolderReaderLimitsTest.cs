using System.Diagnostics;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Application;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>What a disk can hold or do that would hold up a read, or end it without a sentence.</summary>
    [TestFixture]
    public class CardFolderReaderLimitsTest
    {
        private const string AText = "---\nid: LH1-1\n---\n";

        private FolderOnDisk disk = null!;

        [SetUp]
        public void SetUp() => disk = new FolderOnDisk();

        [TearDown]
        public void TearDown() => disk.Dispose();

        /// <summary>Whoever opens a pipe waits until somebody writes into it, and that may be never.</summary>
        [Test]
        public async Task APipeAmongTheCards_IsAnEmptyFileRatherThanAReadThatNeverEnds()
        {
            MakeAPipe("something.md");

            var files = await Reader(TimeSpan.FromSeconds(2)).ReadAsync(disk.At(), CancellationToken.None);

            Assert.That(files, Is.EqualTo([AnEmptyFileOfARepository("something.md")]));
        }

        [Test]
        public async Task AnEmptyFile_IsTheSameAsInARepository()
        {
            disk.Write("something.md", string.Empty);

            var files = await Reader(TimeSpan.FromMinutes(1)).ReadAsync(disk.At(), CancellationToken.None);

            Assert.That(files, Is.EqualTo([AnEmptyFileOfARepository("something.md")]));
        }

        [Test]
        public async Task ADiskThatDoesNotAnswerInTime_IsNotReached()
        {
            var access = await Reader(TimeSpan.Zero).AccessTo(disk.At(), disk.At(), CancellationToken.None);

            Assert.That(access, Is.EqualTo(new FolderAccess.NotReached()));
        }

        /// <summary>A name that is too long is an error of the disk that is neither a missing folder nor a missing right.</summary>
        [Test]
        public async Task AnErrorOfTheDisk_IsNotReachedRatherThanNotThere()
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("Windows answers a name that is too long as a missing folder.");
            }

            var access = await Reader(TimeSpan.FromMinutes(1)).AccessTo(disk.At(new string('x', 300)), disk.At(), CancellationToken.None);

            Assert.That(access, Is.EqualTo(new FolderAccess.NotReached()));
        }

        /// <summary>A folder full of other files would otherwise grow without a limit, as no card is kept of them.</summary>
        [Test]
        public void TheWholePathOfAFileThatIsNoCard_CountsTowardsTheMemory()
        {
            disk.Write($"a/{new string('x', 200)}.txt", AText);

            Assert.That(() => Reader(mostBytes: 600).ReadAsync(disk.At(), CancellationToken.None), Throws.InstanceOf<WorkTrackingReadException>());
        }

        [Test]
        public void TheHeaderOfACard_CountsTowardsTheMemory()
        {
            disk.Write("LH1-1.md", $"---\nid: LH1-1\ntitle: {new string('x', 2000)}\n---\n");

            Assert.That(() => Reader(mostBytes: 1000).ReadAsync(disk.At(), CancellationToken.None), Throws.InstanceOf<WorkTrackingReadException>());
        }

        /// <summary>A disk lists its files in any order. Which of two cards with one ID counts must not change with it.</summary>
        [Test]
        public async Task TheFiles_ComeInTheOrderOfTheirPaths()
        {
            disk.Write("b.md", AText).Write("c/a.md", AText).Write("a.md", AText).Write("Z.md", AText);

            var files = await Reader(TimeSpan.FromMinutes(1)).ReadAsync(disk.At(), CancellationToken.None);

            Assert.That(files.Select(file => file.Path), Is.EqualTo((string[])["Z.md", "a.md", "b.md", "c/a.md"]));
        }

        [Test]
        public async Task AFileThatCannotBeRead_SaysWhy()
        {
            disk.Write("outside/LH1-9.md", AText).Write("cards/LH1-1.md", AText).AddLink("cards/LH1-2.md", "outside/LH1-9.md");
            disk.MakeUnopenable("cards/LH1-1.md");

            var files = await Reader(TimeSpan.FromMinutes(1)).ReadAsync(disk.At("cards"), CancellationToken.None);

            Assert.That(files.Select(file => (file.Header as CardHeader.Unreadable)?.Reason), Is.EqualTo((string[])["Lighthouse could not open it", "a link, which Lighthouse does not follow"]));
        }

        [Test]
        public async Task AFileAnotherProgramReads_IsReadAllTheSame()
        {
            disk.Write("LH1-1.md", AText);
            await using var other = new FileStream(disk.At("LH1-1.md"), FileMode.Open, FileAccess.Read, FileShare.Read);

            var files = await Reader(TimeSpan.FromMinutes(1)).ReadAsync(disk.At(), CancellationToken.None);

            Assert.That(files.Single().Header, Is.InstanceOf<CardHeader.Readable>());
        }

        private static CardFolderReader Reader(long mostBytes) => new(CardRepositoryReadSettings.Default with { MostBytes = mostBytes }, TimeProvider.System);

        private static CardFolderReader Reader(TimeSpan longestTime) => new(CardRepositoryReadSettings.Default with { LongestTime = longestTime }, TimeProvider.System);

        private static CardFile AnEmptyFileOfARepository(string path) => CardHeaderReader.Read(RepositoryFile.From(path, 0, () => new MemoryStream()));

        private void MakeAPipe(string path)
        {
            if (OperatingSystem.IsWindows())
            {
                Assert.Ignore("Only Linux and macOS keep a pipe in a folder.");
            }

            using var making = Process.Start("mkfifo", [disk.At(path)]);
            making.WaitForExit();
            Assert.That(making.ExitCode, Is.Zero, "The pipe for this test could not be made.");
        }
    }
}
