using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;
using Lighthouse.Backend.Tests.Modules.TrackerIntegration.Domain.Cards;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>What a read may take in total, and what things cost that are more than their own bytes.</summary>
    [TestFixture]
    public class ReadAllowanceTest
    {
        [Test]
        public void EverythingIsCountedTogether_UpToExactlyTheLimit()
        {
            var allowance = new ReadAllowance(mostBytes: 1_000);
            allowance.Take(600);
            allowance.Take(400);

            Refusals.AssertTooLarge(1_000, () => allowance.Take(1));
        }

        [Test]
        public void ASizeThatNoMemoryCouldHold_IsRefusedLikeAnyOther()
        {
            var allowance = new ReadAllowance(mostBytes: 1_000);
            allowance.Take(1);

            Refusals.AssertTooLarge(1_000, () => allowance.Take(long.MaxValue));
        }

        [Test]
        public void OneThing_Takes200Bytes() => Refusals.AssertItTakesExactly(200, allowance => allowance.TakeOneThing());

        [Test]
        public void APath_TakesTwoBytesForEachCharacterAsWell() => Refusals.AssertItTakesExactly(2_200, allowance => allowance.TakeAPath(characters: 1_000));

        [TestCase("---\nid: LH1\nlabels: [a, bc]\n---\nThe text costs nothing.\n", 100 + (100 + 4) + (100 + 6) + (100 + 12) + 100 + (100 + 2) + (100 + 4), TestName = "A header takes 100 bytes for each name and value, and two for each of their characters")]
        [TestCase("---\nid: LH1\nid: LH2\n---\n", 2 * 32, TestName = "A header that cannot be read takes its reason")]
        [TestCase("No header.", 0, TestName = "A file without a header takes nothing for it")]
        public void AHeader_IsCountedWithEverythingThatIsKeptOfIt(string text, int bytes)
        {
            Refusals.AssertItTakesExactly(bytes, allowance => allowance.TakeAHeader(CardTexts.FileAt("cards/LH1-1.md", text).Header));
        }

        [Test]
        public void AWholeRead_TakesThePathsAndTheHeadersOfAllItsFiles()
        {
            var read = new CardRepositoryFiles([CardTexts.FileAt("a.md", "---\nid: LH1\n---\n"), CardTexts.FileAt("bc.md", "No header.")]);
            const int TheHeader = 100 + (100 + 4) + (100 + 6);

            Assert.That(ReadAllowance.SizeOf(read), Is.EqualTo(200 + 8 + TheHeader + 200 + 10));
        }
    }
}
