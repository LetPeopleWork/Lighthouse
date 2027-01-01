using Lighthouse.Backend.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode;

namespace Lighthouse.Backend.Tests.Modules.TrackerIntegration.Adapters.Connectors.KanbanAsCode
{
    /// <summary>Lists of changes written out byte by byte: two sizes, and then what to copy or to insert.</summary>
    [TestFixture]
    public class DeltaTest
    {
        private static readonly ReadAllowance Enough = new(1_000_000);

        [Test]
        public void CopiesAndInserts_MakeTheNewContent()
        {
            byte[] changes = [6, 7, 0x91, 4, 2, 2, (byte)'-', (byte)'-', 0x90, 3];

            Assert.That(Delta.Apply("abcdef"u8, changes, Enough), Is.EqualTo("ef--abc"u8.ToArray()));
        }

        [Test]
        public void EveryByteOfAnOffsetAndALength_Counts()
        {
            var from = new byte[0x030303];
            new Random(1).NextBytes(from);
            byte[] sizeOfFrom = [0x83, 0x86, 0x0c];

            using var _ = Assert.EnterMultipleScope();
            Assert.That(Delta.Apply(from, [.. sizeOfFrom, 0x82, 0x02, 0xb7, 0x01, 0x02, 0x01, 0x02, 0x01], Enough), Is.EqualTo(from[0x010201..0x010303]));
            Assert.That(Delta.Apply(from, [.. sizeOfFrom, 0x80, 0x80, 0x04, 0x80], Enough), Is.EqualTo(from[..65_536]), "A copy without a length has 65,536 bytes.");
            Assert.That(Delta.Apply(from, [.. sizeOfFrom, 0x81, 0x80, 0x04, 0xf0, 0x01, 0x00, 0x01], Enough), Is.EqualTo(from[..65_537]));
            Assert.That(Delta.Apply(from, [.. sizeOfFrom, 0x03, 0x92, 0x01, 0x03], Enough), Is.EqualTo(from[0x0100..0x0103]), "The lowest byte of the offset is left out.");
        }

        [TestCase(new byte[] { 5, 3, 0x90, 3 }, TestName = "Changes to another content")]
        [TestCase(new byte[] { 6, 3, 0x91, 4, 3 }, TestName = "A copy that begins inside and ends outside")]
        [TestCase(new byte[] { 6, 3, 0x91, 7, 3 }, TestName = "A copy that begins outside")]
        [TestCase(new byte[] { 6, 3, 0x9f, 0xff, 0xff, 0xff, 0xff, 3 }, TestName = "A copy from far outside")]
        [TestCase(new byte[] { 6, 4, 0x90, 3 }, TestName = "Less content than announced")]
        [TestCase(new byte[] { 6, 2, 0x90, 3 }, TestName = "More content copied than announced")]
        [TestCase(new byte[] { 6, 1, 2, 65, 65 }, TestName = "More content inserted than announced")]
        [TestCase(new byte[] { 6, 3, 0, 0x90, 3 }, TestName = "A step git has no meaning for")]
        [TestCase(new byte[] { 6, 3, 3, 65, 65 }, TestName = "An insert that is cut")]
        [TestCase(new byte[] { 6, 3, 0x91, 0 }, TestName = "A copy that is cut")]
        [TestCase(new byte[] { 6, 0x83 }, TestName = "A size that is cut")]
        [TestCase(new byte[] { }, TestName = "No changes at all")]
        [TestCase(new byte[] { 6, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0x7f }, TestName = "A size that is no number any more")]
        [TestCase(new byte[] { 6, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff }, TestName = "A size that is still not complete after nine bytes")]
        public void ChangesThatDoNotFit_AreRefused(byte[] changes)
        {
            Refusals.AssertNotUnderstood(() => Delta.Apply("abcdef"u8, changes, Enough));
        }

        [Test]
        public void TheAnnouncedSize_IsCounted()
        {
            byte[] changes = [6, 9, 0x90, 6, 0x90, 3];

            Refusals.AssertItTakesExactly(9, allowance => Delta.Apply("abcdef"u8, changes, allowance));
        }

        [Test]
        public void AHugeAnnouncedSize_IsRefusedBeforeItsMemoryIsTaken()
        {
            const int TheLimit = 1_000;
            byte[] tenMegabytesAnnounced = [6, 0x80, 0xad, 0xe2, 0x04, 0x90, 6];
            var before = GC.GetAllocatedBytesForCurrentThread();

            Refusals.AssertTooLarge(TheLimit, () => Delta.Apply("abcdef"u8, tenMegabytesAnnounced, new ReadAllowance(TheLimit)));

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(1_000_000));
        }
    }
}
