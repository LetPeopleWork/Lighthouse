using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using Lighthouse.Backend.Tests.TestHelpers;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    [TestFixture]
    public class CardFolderTest
    {
        private static readonly string[] ListedStates = ["Backlog", "Next", "Implementation", "Verification", "Done"];

        public enum CardFileKind
        {
            Valid,
            WithoutAHeader,
            HeaderThatIsNoYaml,
            LargerThanOneMegabyte,
            WithoutATitle,
            StatusThatDiffersFromTheLastMove,
            IdOfAnotherFile,
            IdOfAnotherWorkflow,
        }

        [Test]
        public void EveryMarkdownFileInTheFolder_IsACardOrAnUnreadableOne_ExactlyOnce()
        {
            SeededProperty.Holds(AFolder, OneFileLessOrOneMistakeLess, WhatIsWrongWith);
        }

        private static readonly TestCaseData[] WhenAnIdIsKnown =
        [
            Row("the ID and its file agree", ["LH1-12"], [("LH1-12", "LH1-12-login.md")], []),
            Row("a file name without an ID speaks against nothing", ["LH1-12"], [("LH1-12", "login.md")], []),
            Row("a header with a wrong key", ["LH1-12"], [("LH-12", "LH1-12-login.md")], ["LH1-12-login.md"]),
            Row("a header without an ID", ["LH1-12"], [("''", "LH1-12-login.md")], ["LH1-12-login.md"]),
            Row("a file name with another stored item", ["LH1-7", "LH1-12"], [("LH1-7", "LH1-12-login.md")], ["LH1-12-login.md"]),
            Row("one ID in two files", ["LH1-7", "LH1-12"], [("LH1-7", "LH1-7.md"), ("LH1-7", "login.md")], ["login.md"]),
            Row("one ID in two files that both begin with it", ["LH1-7"], [("LH1-7", "LH1-7.md"), ("LH1-7", "LH1-7-copy.md")], []),
            Row("an ID that begins with another one, both here", ["LH1-1", "LH1-1-a"], [("LH1-1", "LH1-1.md"), ("LH1-1-a", "LH1-1-a.md")], []),
            Row("an ID that begins with another one, the longer one is meant", ["LH1-1", "LH1-1-a"], [("LH1-1", "LH1-1-a.md")], ["LH1-1-a.md"]),
            Row("the rest of the file name went into the header", ["LH1-12"], [("LH1-12-login", "LH1-12-login.md")], ["LH1-12-login.md"]),
            Row("a new card whose ID begins with that of another one", ["LH1-12"], [("LH1-12-login", "LH1-12-login.md"), ("LH1-12", "LH1-12.md")], []),
            Row("a number that only begins alike", ["LH1-1"], [("LH1-12", "LH1-12.md")], []),
            Row("a new card", ["LH1-1"], [("LH1-2", "LH1-2.md")], []),
        ];

        [TestCaseSource(nameof(WhenAnIdIsKnown))]
        public void AFileWhoseCardCouldBeAnotherItem_IsInDoubtAndEverythingStoredStays(string[] stored, (string Id, string File)[] files, string[] inDoubt)
        {
            string[] storedAndOneThatIsGone = [.. stored, "LH1-99"];

            var kept = TheFolderOf([.. files.Select(file => ACard(file.Id, file.File))]).KeptAmong(storedAndOneThatIsGone, ListedStates);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(kept.FilesInDoubt, Is.EqualTo(inDoubt.Select(name => $"features/cards/{name}")));
            Assert.That(storedAndOneThatIsGone.Where(kept.Ids.Contains), Is.EqualTo(inDoubt.Length > 0 ? storedAndOneThatIsGone : storedAndOneThatIsGone.Where(id => files.Any(file => file.Id == id))));
        }

        [Test]
        public void ACardInDoubtThatIsNotStoredYet_IsNeverStoredSoNoLaterRefreshTakesItForKnown()
        {
            var folder = TheFolderOf(ACard("LH1-12-login", "LH1-12-login.md"), ACard("LH1-13", "LH1-13.md"));
            string[] stored = ["LH1-12"];

            for (var refresh = 1; refresh <= 2; refresh++)
            {
                var kept = folder.KeptAmong(stored, ListedStates);
                stored = [.. stored.Where(kept.Ids.Contains).Union(kept.CardsToStore.Select(card => card.Id))];

                using var _ = Assert.EnterMultipleScope();
                Assert.That(stored, Is.EqualTo((string[])["LH1-12", "LH1-13"]), $"after refresh {refresh}");
                Assert.That(kept.FilesInDoubt, Is.EqualTo((string[])["features/cards/LH1-12-login.md"]), $"in refresh {refresh}");
            }
        }

        [Test]
        public void ACardInDoubt_NeverOverwritesTheStoredItemItsHeaderNames()
        {
            var kept = TheFolderOf(ACard("LH1-7", "LH1-12-login.md"), ACard("LH1-8", "LH1-8.md")).KeptAmong(["LH1-7", "LH1-8", "LH1-12"], ListedStates);

            Assert.That(kept.CardsToStore.Select(card => card.Id), Is.EqualTo((string[])["LH1-8"]));
        }

        [Test]
        public void AnItemWhoseCardIsInAStateTheUnitDoesNotList_DoesNotStay()
        {
            var folder = TheFolderOf(ACard("LH1-1", "LH1-1.md", "done"), ACard("LH1-2", "LH1-2.md", "next"));

            Assert.That(folder.KeptAmong(["LH1-1", "LH1-2"], ["next"]).Ids, Is.EquivalentTo((string[])["LH1-2"]));
        }

        [Test]
        public void AnItemWhoseCardCannotBeRead_StaysWhateverTheUnitLists()
        {
            var folder = TheFolderOf(ACard("LH1-1", "LH1-1.md", "review"));

            var kept = folder.KeptAmong(["LH1-1", "LH1-2"], []);

            using var _ = Assert.EnterMultipleScope();
            Assert.That(kept.Ids, Is.EquivalentTo((string[])["LH1-1"]));
            Assert.That(kept.FilesInDoubt, Is.Empty);
        }

        [Test]
        public void ACardThatCannotBeRead_GivesTheUnitNoItemItDoesNotHoldYet()
        {
            var folder = TheFolderOf(ACard("LH1-1", "LH1-1.md", "review"), ACard("LH1-2", "LH1-2.md", "next"));

            Assert.That(folder.KeptAmong(["LH1-2"], ["next"]).Ids, Is.EquivalentTo((string[])["LH1-2"]));
        }

        [Test]
        public void CardsWithTheSameId_AreAllUnreadableAndNameEachOther()
        {
            var folder = TheFolderOf(ACard("LH1-1", "LH1-1.md"), ACard("LH1-1", "LH1-1-copy.md"), ACard("LH1-2", "LH1-2.md"));

            using var _ = Assert.EnterMultipleScope();
            Assert.That(folder.Cards.Select(card => card.Id), Is.EqualTo((string[])["LH1-2"]));
            Assert.That(
                folder.Unreadable.Select(card => (card.Name, card.Reason)),
                Is.EqualTo(new[] { ("LH1-1", "its ID is also in LH1-1.md"), ("LH1-1", "its ID is also in LH1-1-copy.md") }));
        }

        [Test]
        public void ACardWithTheIdOfAnUnreadableOne_IsUnreadableToo()
        {
            var folder = TheFolderOf(ACard("LH1-1", "LH1-1.md"), ACard("LH1-1", "LH1-1-copy.md", "review"));

            Assert.That(folder.Unreadable.Select(card => card.Reason), Is.EqualTo((string[])["unknown state 'review', a move to the unknown state 'review'", "its ID is also in LH1-1-copy.md"]));
        }

        [TestCase("sources: [{ paths: [cards, old, new] }]", "No cards were found in 'features/old', 'features/new', the folders named in features/workflow.md.")]
        [TestCase("sources: [{ paths: [old] }]", "No cards were found in 'features/old', the folder named in features/workflow.md.")]
        public void AFolderWithoutACard_RefusesTheWholeRead(string sources, string message)
        {
            var verdict = CardFolder.From([ACard("LH1-1", "LH1-1.md")], TheWorkflow($"key: LH1\n{States}{sources}"));

            Assert.That((verdict as CardFolderVerdict.Refused)?.Message, Is.EqualTo(message));
        }

        private static TestCaseData Row(string name, string[] stored, (string Id, string File)[] files, string[] inDoubt)
            => new TestCaseData(stored, files, inDoubt).SetArgDisplayNames(name);

        private static MadeUpFolder AFolder(Random random)
            => new([.. Enumerable.Range(0, random.Next(0, 21)).Select(number => new MadeUpFile(number, (CardFileKind)random.Next(Enum.GetValues<CardFileKind>().Length)))]);

        private static IEnumerable<MadeUpFolder> OneFileLessOrOneMistakeLess(MadeUpFolder folder)
            => folder.Files.Select(file => new MadeUpFolder([.. folder.Files.Where(other => other != file)]))
                .Concat(folder.Files.Where(file => file.Kind != CardFileKind.Valid)
                    .Select(file => new MadeUpFolder([.. folder.Files.Select(other => other == file ? file with { Kind = CardFileKind.Valid } : other)])));

        private static string? WhatIsWrongWith(MadeUpFolder made)
        {
            CardFile[] elsewhere = [FileAt("features/README.md", "Not a card."), FileAt("features/cards/old/LH1-1.md", "Too deep to be a card.")];
            var verdict = CardFolder.From(made.Files.Select(file => file.Read()).Concat(elsewhere), TheWorkflow());
            if (made.Files.Count == 0)
            {
                return verdict is CardFolderVerdict.Refused ? null : "a folder without a file was read as if every card had been deleted";
            }

            if (verdict is not CardFolderVerdict.Read read)
            {
                return "a folder with files was refused";
            }

            var cards = read.Folder.Cards.Select(card => card.File.Name).Order(StringComparer.Ordinal).ToList();
            var unreadable = read.Folder.Unreadable.Select(card => card.File.Name).Order(StringComparer.Ordinal).ToList();
            var twice = made.Files.Where(file => file.Kind == CardFileKind.IdOfAnotherFile).Select(_ => MadeUpFile.TheSharedId).ToList();
            var expectedCards = made.Files.Where(file => file.Kind == CardFileKind.Valid || (file.Kind == CardFileKind.IdOfAnotherFile && twice.Count == 1))
                .Select(file => file.Name).Order(StringComparer.Ordinal).ToList();
            var expectedUnreadable = made.Files.Select(file => file.Name).Except(expectedCards).Order(StringComparer.Ordinal).ToList();

            return cards.SequenceEqual(expectedCards) && unreadable.SequenceEqual(expectedUnreadable)
                ? null
                : $"cards [{string.Join(", ", cards)}] and unreadable [{string.Join(", ", unreadable)}], but it should be [{string.Join(", ", expectedCards)}] and [{string.Join(", ", expectedUnreadable)}]";
        }

        private sealed record MadeUpFolder(IReadOnlyList<MadeUpFile> Files)
        {
            public override string ToString() => string.Join(Environment.NewLine, Files);
        }

        private sealed record MadeUpFile(int Number, CardFileKind Kind)
        {
            public const string TheSharedId = "LH1-same";

            public string Name => $"card-{Number}.md";

            public CardFile Read() => Kind switch
            {
                CardFileKind.WithoutAHeader => FileAt(Path, "Just text."),
                CardFileKind.HeaderThatIsNoYaml => FileAt(Path, WithHeader("id: [")),
                CardFileKind.LargerThanOneMegabyte => CardHeaderReader.Read(RepositoryFile.From(Path, RepositoryFile.LargestInBytes + 1, () => Stream.Null)),
                CardFileKind.WithoutATitle => FileAt(Path, WithHeader($"id: LH1-{Number}\nstatus: next\ntransitions: [{{ to: next, at: 2026-11-02T09:00:00Z }}]")),
                CardFileKind.StatusThatDiffersFromTheLastMove => FileAt(Path, WithHeader($"id: LH1-{Number}\ntitle: A\nstatus: done\ntransitions: [{{ to: next, at: 2026-11-02T09:00:00Z }}]")),
                CardFileKind.IdOfAnotherFile => ACard(TheSharedId, Name),
                CardFileKind.IdOfAnotherWorkflow => ACard($"FEAT-{Number}", Name),
                _ => ACard($"LH1-{Number}", Name),
            };

            private string Path => $"features/cards/{Name}";
        }
    }
}
