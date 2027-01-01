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
