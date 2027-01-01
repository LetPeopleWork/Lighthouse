using System.Buffers;
using System.Text;
using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Folders as git packs them, made in the test. The expected paths and IDs are written down beside them.</summary>
    [TestFixture]
    public class RepositoryFoldersTest
    {
        private const string AFile = "100644";

        private const string AProgram = "100755";

        private const string ALink = "120000";

        private const string AFolder = "40000";

        private const string AnotherRepository = "160000";

        private const int MuchMoreThanNeeded = 1_000_000;

        private static readonly byte[] TheWorkflow = Id(1);

        private static readonly byte[] TheCard = Id(2);

        private static readonly byte[] TheLink = Id(3);

        private static readonly byte[] SomethingElse = Id(4);

        [Test]
        public void EveryMarkdownFile_IsNamedWithItsPathAndItsId()
        {
            var made = new Made();
            var cards = made.Folder((AFile, "Größe.md", TheCard), (AProgram, "export.md", TheCard), (ALink, "newest.md", TheLink), (AFile, "picture.png", SomethingElse));
            var features = made.Folder((AFolder, "cards", cards), (AFile, "workflow.md", TheWorkflow), (AFile, "README.MD", SomethingElse));
            var root = made.Folder((AFolder, "archive.md", cards), (AFolder, "features", features), (AnotherRepository, "other.md", SomethingElse), (AFile, "md", SomethingElse));

            Assert.That(made.MarkdownFilesBelow(root, MuchMoreThanNeeded), Is.EquivalentTo(new Dictionary<string, ObjectId>
            {
                ["features/workflow.md"] = new(TheWorkflow),
                ["features/cards/Größe.md"] = new(TheCard),
                ["features/cards/export.md"] = new(TheCard),
                ["features/cards/newest.md"] = new(TheLink),
                ["archive.md/Größe.md"] = new(TheCard),
                ["archive.md/export.md"] = new(TheCard),
                ["archive.md/newest.md"] = new(TheLink),
            }));
        }

        [Test]
        public void TheLongerIdsOfTheNewerFormat_AreReadWhole()
        {
            var card = Enumerable.Range(1, 32).Select(number => (byte)number).ToArray();
            var made = new Made(ObjectFormat.Sha256);
            var root = made.Folder((AFile, "a.md", card), (AFile, "b.md", card));

            Assert.That(made.MarkdownFilesBelow(root, MuchMoreThanNeeded), Is.EquivalentTo(new Dictionary<string, ObjectId> { ["a.md"] = new(card), ["b.md"] = new(card) }));
        }

        [Test]
        public void NamesThatAreNotUtf8_StayDifferentAndAreWrittenTheWayGitShowsThem()
        {
            var made = new Made();
            var folder = made.Add(PackWriter.Folder,
            [
                .. "100644 Gr"u8, 0xe4, 0xdf, .. "e.md\0"u8, .. TheCard,
                .. "100644 Gr"u8, 0xf6, 0xdf, .. "e.md\0"u8, .. TheCard,
                .. "100644 Gr\\344\\337e.md\0"u8, .. TheWorkflow,
                .. "100644 Größe.md\0"u8, .. TheCard,
            ]);

            Assert.That(made.MarkdownFilesBelow(folder, MuchMoreThanNeeded), Is.EquivalentTo(new Dictionary<string, ObjectId>
            {
                [@"Gr\344\337e.md"] = new(TheCard),
                [@"Gr\366\337e.md"] = new(TheCard),
                [@"Gr\\344\\337e.md"] = new(TheWorkflow),
                ["Größe.md"] = new(TheCard),
            }));
        }

        private static IEnumerable<TestCaseData> FoldersGitWouldNotMake()
        {
            yield return Row("An entry without an end", "100644 a.md"u8.ToArray());
            yield return Row("An ID that is cut", [.. "100644 a.md\0"u8, .. new byte[19]]);
            yield return Row("An entry without a kind", [.. "a.md\0"u8, .. new byte[20]]);
            yield return Row("A kind that is no number", [.. "1006x4 a.md\0"u8, .. new byte[20]]);
            yield return Row("A kind git does not have", [.. "10000 a.md\0"u8, .. new byte[20]]);
            yield return Row("A name with a folder in it", [.. "100644 cards/a.md\0"u8, .. new byte[20]]);
            yield return Row("The same name twice", [.. "100644 a.md\0"u8, .. new byte[20], .. "100644 a.md\0"u8, .. new byte[20]]);
            yield return Row("A folder that was not sent", [.. "40000 cards\0"u8, .. new byte[20]]);

            static TestCaseData Row(string name, byte[] folder) => new TestCaseData(folder) { TestName = name };
        }

        [TestCaseSource(nameof(FoldersGitWouldNotMake))]
        public void AFolderGitWouldNotMake_EndsTheRead(byte[] folder)
        {
            var made = new Made();
            var root = made.Add(PackWriter.Folder, folder);

            Refusals.AssertNotUnderstood(() => made.MarkdownFilesBelow(root, MuchMoreThanNeeded));
        }

        [Test]
        public void AFolderWithoutAName_EndsTheRead()
        {
            var made = new Made();
            var root = made.Folder((AFolder, string.Empty, made.Folder((AFile, "a.md", TheCard))));

            Refusals.AssertNotUnderstood(() => made.MarkdownFilesBelow(root, MuchMoreThanNeeded));
        }

        [Test]
        public void ACommitThatDoesNotBeginWithItsFolder_EndsTheRead()
        {
            var made = new Made();
            var root = made.Folder((AFile, "a.md", TheCard));
            var commit = made.Add(PackWriter.Commit, Encoding.ASCII.GetBytes($"root {Convert.ToHexStringLower(root)}\n"));

            Refusals.AssertNotUnderstood(() => made.MarkdownFilesOf(commit, new ReadAllowance(MuchMoreThanNeeded)));
        }

        [TestCase("tree ce01", TestName = "A commit that is cut")]
        [TestCase("", TestName = "An empty commit")]
        public void ACommitGitWouldNotMake_EndsTheRead(string text)
        {
            var made = new Made();
            var commit = made.Add(PackWriter.Commit, Encoding.ASCII.GetBytes(text));

            Refusals.AssertNotUnderstood(() => made.MarkdownFilesOf(commit, new ReadAllowance(MuchMoreThanNeeded)));
        }

        [Test]
        public void ACommitThatWasNotSent_EndsTheRead()
        {
            Refusals.AssertNotUnderstood(() => new Made().MarkdownFilesOf(Id(1), new ReadAllowance(MuchMoreThanNeeded)));
        }

        [Test]
        public void EveryEntry_IsCountedEachTime_AndThePathsOfFoldersAndMarkdownFilesAsWell()
        {
            var made = new Made();
            var cards = made.Folder((AFile, "1.md", TheCard), (AFile, "notes.txt", SomethingElse));
            var root = made.Folder((AFolder, "a", cards), (AFolder, "b", cards), (AnotherRepository, "other", SomethingElse));
            const int Entries = 7 * 200;
            var bytesOfTheRoot = (2 * ("40000 a".Length + 21)) + "160000 other".Length + 21;
            var bytesOfTheCards = "100644 1.md".Length + 21 + "100644 notes.txt".Length + 21;
            const int TwoFolders = 2 * (200 + (2 * 2));
            const int TwoFiles = 2 * (200 + (2 * 6));

            Refusals.AssertItTakesExactly(Entries + bytesOfTheRoot + (2 * bytesOfTheCards) + TwoFolders + TwoFiles, allowance => made.MarkdownFilesOf(made.CommitOf(root), allowance));
        }

        [Test]
        public void ANameThatIsNotUtf8_IsCountedAsLongAsItCanBecome()
        {
            var made = new Made();
            byte[] entry = [.. "100644 Gr"u8, 0xf6, .. ".md\0"u8, .. TheCard];
            var root = made.Add(PackWriter.Folder, entry);
            const int FourForEachByteOfTheName = 4 * 6;

            Refusals.AssertItTakesExactly(200 + entry.Length + 200 + (2 * FourForEachByteOfTheName), allowance => made.MarkdownFilesOf(made.CommitOf(root), allowance));
        }

        [Test]
        public void AFolderThatHoldsItselfUnderManyNames_EndsAtTheLimit()
        {
            var made = new Made();
            var folder = made.Folder((AFile, "notes.txt", SomethingElse));
            for (var level = 0; level < 60; level++)
            {
                folder = made.Folder((AFolder, "a", folder), (AFolder, "b", folder));
            }

            Refusals.AssertTooLarge(MuchMoreThanNeeded, () => made.MarkdownFilesBelow(folder, MuchMoreThanNeeded));
        }

        [Test]
        public void ALongName_IsCountedEachTimeItIsWalkedOver_AlsoWhenItIsNoMarkdownFile()
        {
            var made = new Made();
            var folder = made.Folder((AFile, new string('x', 10_000), SomethingElse));
            var root = made.Folder([.. Enumerable.Range(0, 200).Select(number => (AFolder, $"{number}", folder))]);

            Refusals.AssertTooLarge(MuchMoreThanNeeded, () => made.MarkdownFilesBelow(root, MuchMoreThanNeeded));
        }

        [Test]
        public void AChainOfFoldersWithLongNames_EndsBeforeItsPathsFillTheMemory()
        {
            const int TheLimit = 20_000_000;
            var made = new Made();
            var name = new string('x', 1_000);
            var folder = made.Folder((AFile, "a.md", TheCard));
            for (var level = 0; level < 5_000; level++)
            {
                folder = made.Folder((AFolder, name, folder));
            }

            var commit = made.CommitOf(folder);
            var objects = made.Unpacked();
            var before = GC.GetAllocatedBytesForCurrentThread();

            Refusals.AssertTooLarge(TheLimit, () => RepositoryFolders.MarkdownFilesOf(new ObjectId(commit), objects, new ReadAllowance(TheLimit)));

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(TheLimit + 1_000_000));
        }

        private static byte[] Id(byte number) => [.. Enumerable.Repeat(number, 20)];

        private sealed class Made(ObjectFormat format)
        {
            private readonly PackWriter writer = new(format);

            public Made()
                : this(ObjectFormat.Sha1)
            {
            }

            public byte[] Add(int kind, byte[] content)
            {
                writer.Add(kind, content);
                return PackWriter.IdOf(format, kind, content);
            }

            public byte[] Folder(params (string Kind, string Name, byte[] Id)[] entries)
                => Add(PackWriter.Folder, [.. entries.SelectMany(entry => (byte[])[.. Encoding.UTF8.GetBytes($"{entry.Kind} {entry.Name}\0"), .. entry.Id])]);

            public byte[] CommitOf(byte[] root) => Add(PackWriter.Commit, Encoding.ASCII.GetBytes($"tree {Convert.ToHexStringLower(root)}\nauthor Alex\n\nA message.\n"));

            public PackedObjects Unpacked() => PackedObjects.Unpack(new ReadOnlySequence<byte>(writer.Pack()), format, new ReadAllowance(1_000_000_000));

            public IReadOnlyDictionary<string, ObjectId> MarkdownFilesBelow(byte[] root, long mostBytes) => MarkdownFilesOf(CommitOf(root), new ReadAllowance(mostBytes));

            public IReadOnlyDictionary<string, ObjectId> MarkdownFilesOf(byte[] commit, ReadAllowance allowance) => RepositoryFolders.MarkdownFilesOf(new ObjectId(commit), Unpacked(), allowance);
        }
    }
}
