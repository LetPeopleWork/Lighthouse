using System.Security.Cryptography;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Platform.DatabaseManagement
{
    /// <summary>
    /// Runs with a given key, so no case pays for deriving one from a password. The seed is in the name of every case.
    /// </summary>
    [TestFixture]
    public class SealedSegmentsTest
    {
        private const int Segment = ReferenceBackupFile.SegmentLength;

        private const int SealedSegment = ReferenceBackupFile.SealedSegmentLength;

        private static readonly byte[] Key = RandomNumberGenerator.GetBytes(32);

        private static readonly byte[] KeyOfAnotherFile = RandomNumberGenerator.GetBytes(32);

        private static readonly int[] LengthsAroundTheSegmentBorders =
            [0, 1, Segment - 1, Segment, Segment + 1, 2 * Segment, 3 * Segment];

        private static readonly int[] Seeds = [1, 2, 3, 4, 5];

        public enum Change
        {
            OneBitFlipped,
            CutAnywhere,
            BytesAdded,
            ASegmentRemoved,
            ASegmentRepeated,
            TwoSegmentsExchanged,
            ASegmentFromAnotherFile,
        }

        private static readonly (int Length, int Seed)[] Samples =
        [
            .. LengthsAroundTheSegmentBorders.Select(length => (length, 42)),
            .. Seeds.Select(seed => (new Random(seed).Next(4 * Segment), seed)),
        ];

        private static IEnumerable<TestCaseData> Contents()
        {
            return Samples.Select(sample => new TestCaseData(sample.Length, sample.Seed));
        }

        private static IEnumerable<TestCaseData> ChangedContents()
        {
            return
                from change in Enum.GetValues<Change>()
                from sample in Samples
                where sample.Length >= ShortestContentFor(change)
                select new TestCaseData(sample.Length, sample.Seed, change);
        }

        [TestCaseSource(nameof(Contents))]
        public void Seal_ContentOfAnyLength_FollowsThePublishedFormat(int length, int seed)
        {
            var content = Content(length, seed);

            Assert.That(ReferenceBackupFile.OpenSegments(Seal(content), Key).AsSpan().SequenceEqual(content), Is.True);
        }

        [TestCaseSource(nameof(Contents))]
        public void Open_WhatThePublishedFormatDescribes_BringsBackTheContent(int length, int seed)
        {
            var content = Content(length, seed);

            var (answer, opened) = Open(ReferenceBackupFile.SealSegments(content, Key));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(BackupOpening.Opened));
                Assert.That(opened.AsSpan().SequenceEqual(content), Is.True, "The opened content differs from what was sealed.");
            }
        }

        [TestCaseSource(nameof(ChangedContents))]
        public void Open_ContentChangedAfterItWasSealed_AnswersChanged(int length, int seed, Change change)
        {
            var content = Content(length, seed);
            // Sealed by the product: a nonce that is wrong in the same way on both sides must not hide behind another refusal.
            var changed = WithChange(Seal(content), content, change, new Random(seed));

            Assert.That(Open(changed).Answer, Is.EqualTo(BackupOpening.Changed));
        }

        [Test]
        public void Open_CutAtAnySegmentBorder_AnswersChanged()
        {
            var sealedContent = Seal(Content((3 * Segment) + 1, seed: 42));

            var bordersLetThrough = Enumerable.Range(0, 4)
                .Where(segments => Open(sealedContent[..(segments * SealedSegment)]).Answer != BackupOpening.Changed);

            Assert.That(bordersLetThrough, Is.Empty, "Content cut after this many segments was taken for whole.");
        }

        [Test]
        public void Open_EmptySegmentAfterAFullOne_AnswersChanged()
        {
            var sealedContent = ReferenceBackupFile.SealSegmentsWithAnEmptyLastOne(Content(2 * Segment, seed: 42), Key);

            Assert.That(Open(sealedContent).Answer, Is.EqualTo(BackupOpening.Changed));
        }

        private static int ShortestContentFor(Change change) => change switch
        {
            Change.ASegmentRemoved => Segment + 1,
            Change.TwoSegmentsExchanged => 2 * Segment,
            _ => 0,
        };

        // A removed segment is never the last one: that is a cut at a segment border, which has a test of its own.
        private static byte[] WithChange(byte[] sealedContent, byte[] content, Change change, Random random)
        {
            var segments = sealedContent.Chunk(SealedSegment).ToList();
            var picked = random.Next(segments.Count);

            switch (change)
            {
                case Change.OneBitFlipped:
                    var place = random.Next(sealedContent.Length);
                    return [.. sealedContent[..place], (byte)(sealedContent[place] ^ (1 << random.Next(8))), .. sealedContent[(place + 1)..]];
                case Change.CutAnywhere:
                    return sealedContent[..random.Next(sealedContent.Length)];
                case Change.BytesAdded:
                    return [.. sealedContent, .. new byte[random.Next(1, 2 * SealedSegment)]];
                case Change.ASegmentRemoved:
                    segments.RemoveAt(random.Next(segments.Count - 1));
                    break;
                case Change.ASegmentRepeated:
                    segments.Insert(picked, segments[picked]);
                    break;
                case Change.TwoSegmentsExchanged:
                    (segments[0], segments[1]) = (segments[1], segments[0]);
                    break;
                case Change.ASegmentFromAnotherFile:
                    segments[picked] = ReferenceBackupFile.SealSegments(content, KeyOfAnotherFile).Chunk(SealedSegment).ElementAt(picked);
                    break;
            }

            return [.. segments.SelectMany(segment => segment)];
        }

        private static byte[] Content(int length, int seed)
        {
            var content = new byte[length];
            new Random(seed).NextBytes(content);
            return content;
        }

        private static byte[] Seal(byte[] content)
        {
            using var segments = new SealedSegments(Key);
            using var sealedContent = new MemoryStream();
            segments.Seal(new MemoryStream(content), sealedContent);
            return sealedContent.ToArray();
        }

        private static (BackupOpening Answer, byte[] Content) Open(byte[] sealedContent)
        {
            using var segments = new SealedSegments(Key);
            using var content = new MemoryStream();
            var answer = segments.Open(new MemoryStream(sealedContent), content);
            return (answer, content.ToArray());
        }
    }
}
