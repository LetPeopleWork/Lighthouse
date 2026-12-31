using Lighthouse.Backend.Modules.TrackerIntegration.Domain.Cards;
using static Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards.CardTexts;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards
{
    /// <summary>The files a folder names come in the order of their paths, so the same mistake reads the same in every log.</summary>
    [TestFixture]
    public class CardFolderOrderTest
    {
        [Test]
        public void ACardWhoseIdIsInOtherFilesToo_NamesThemInOrder()
        {
            var folder = TheFolderOf(ACard("LH1-1", "c.md"), ACard("LH1-1", "b.md"), ACard("LH1-1", "a.md"));

            Assert.That(
                folder.Unreadable.Select(card => (card.File.Name, card.Reason)),
                Is.EqualTo(new[] { ("a.md", "its ID is also in b.md, c.md"), ("b.md", "its ID is also in a.md, c.md"), ("c.md", "its ID is also in a.md, b.md") }));
        }

        [Test]
        public void TheFilesInDoubt_ComeInOrderWhetherTheyCanBeReadOrNot()
        {
            var folder = TheFolderOf(ACard("LH1-7", "LH1-9.md"), ACard("''", "a.md"));

            Assert.That(folder.KeptAmong(["LH1-9"], ["Next"]).FilesInDoubt, Is.EqualTo((string[])["features/cards/LH1-9.md", "features/cards/a.md"]));
        }
    }
}
