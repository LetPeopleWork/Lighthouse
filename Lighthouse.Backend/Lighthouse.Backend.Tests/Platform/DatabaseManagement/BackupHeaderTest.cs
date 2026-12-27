using System.Buffers.Binary;
using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Platform.DatabaseManagement
{
    [TestFixture]
    public class BackupHeaderTest
    {
        private static readonly byte[] IntactHeader = ReferenceBackupFile.Write([], "any password");

        [Test]
        public void TryRead_AnyByteAfterTheVersionChanged_AnswersChanged()
        {
            var positionsWithAnotherAnswer = Enumerable
                .Range(ReferenceBackupFile.KeyDerivationAt, ReferenceBackupFile.HeaderLength - ReferenceBackupFile.KeyDerivationAt)
                .Where(position => RefusalOf(With(position, (byte)(IntactHeader[position] ^ 1))) != BackupOpening.Changed);

            Assert.That(positionsWithAnotherAnswer, Is.Empty,
                "Damage at these positions is not recognised as damage, so it would be read or blamed on the password.");
        }

        [Test]
        public void TryRead_FileThatEndsWithTheMarker_AnswersChanged()
        {
            Assert.That(RefusalOf(IntactHeader[..ReferenceBackupFile.FormatVersionAt]), Is.EqualTo(BackupOpening.Changed));
        }

        [Test]
        public void TryRead_FormatVersionZero_AnswersUnknownFormat()
        {
            Assert.That(RefusalOf(With(ReferenceBackupFile.FormatVersionAt, 0)), Is.EqualTo(BackupOpening.UnknownFormat));
        }

        [Test]
        public void TryRead_KeyDerivationZeroWithAFittingChecksum_AnswersUnknownFormat()
        {
            var header = ReferenceBackupFile.WithAFittingChecksum(With(ReferenceBackupFile.KeyDerivationAt, 0));

            Assert.That(RefusalOf(header), Is.EqualTo(BackupOpening.UnknownFormat));
        }

        [TestCase(600_000u, null)]
        [TestCase(10_000_000u, null)]
        [TestCase(uint.MaxValue, BackupOpening.UnknownFormat)]
        public void TryRead_IterationsWithAFittingChecksum_AreAcceptedUpToTenMillion(uint iterations, object? expectedRefusal)
        {
            var header = IntactHeader.ToArray();
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(ReferenceBackupFile.IterationsAt), iterations);

            Assert.That(RefusalOf(ReferenceBackupFile.WithAFittingChecksum(header)), Is.EqualTo(expectedRefusal));
        }

        private static byte[] With(int position, byte value)
        {
            var header = IntactHeader.ToArray();
            header[position] = value;
            return header;
        }

        private static BackupOpening? RefusalOf(byte[] file)
        {
            BackupHeader.TryRead(file, out _, out var refusal);
            return refusal;
        }
    }
}
