using Lighthouse.Backend.Platform.DatabaseManagement;
using Lighthouse.Backend.Tests.TestHelpers;

namespace Lighthouse.Backend.Tests.Platform.DatabaseManagement
{
    [TestFixture]
    public class SealedBackupFileTest
    {
        private const string Password = "password of the backup";

        private static readonly byte[] Content = new byte[ReferenceBackupFile.SegmentLength + 1];

        private string folder = null!;

        private string SealedPath => Path.Combine(folder, "sealed");

        private string ArchivePath => Path.Combine(folder, "archive");

        [SetUp]
        public void CreateTheFolder()
        {
            folder = Directory.CreateTempSubdirectory("sealed-backup-file-test-").FullName;
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            Directory.Delete(folder, recursive: true);
        }

        [Test]
        public void Open_UnchangedFile_LeavesItsContentAsTheArchive()
        {
            File.WriteAllBytes(SealedPath, ReferenceBackupFile.Write(Content, Password));

            var answer = SealedBackupFile.Open(SealedPath, ArchivePath, Password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(BackupOpening.Opened));
                Assert.That(File.ReadAllBytes(ArchivePath), Is.EqualTo(Content));
            }
        }

        [Test]
        public void Open_OnlyTheLastSegmentChanged_LeavesNoArchiveOfTheSegmentsBefore()
        {
            var file = ReferenceBackupFile.Write(Content, Password);
            file[^1] ^= 1;

            ThenTheFileIsRefusedAndLeavesNoArchive(file, Password, BackupOpening.Changed);
        }

        [Test]
        public void Open_AnotherPassword_LeavesNoArchive()
        {
            ThenTheFileIsRefusedAndLeavesNoArchive(ReferenceBackupFile.Write(Content, Password), "another password", BackupOpening.WrongPassword);
        }

        [Test]
        public void Open_AnotherFormatVersion_LeavesNoArchive()
        {
            var file = ReferenceBackupFile.Write(Content, Password);
            file[ReferenceBackupFile.FormatVersionAt] = 2;

            ThenTheFileIsRefusedAndLeavesNoArchive(file, Password, BackupOpening.UnknownFormat);
        }

        [Test]
        public void Write_ContentFailsAfterItsFirstSegment_LeavesNoSealedFile()
        {
            using var content = new ContentThatFailsAfterItsFirstSegment();

            Assert.Throws<IOException>(() => SealedBackupFile.Write(content, SealedPath, Password));

            Assert.That(File.Exists(SealedPath), Is.False, "A file that is only half written would look like a backup.");
        }

        [Test]
        [Platform("Linux", Reason = "Only Linux has a device that refuses every write as a full disk does.")]
        public void Write_DiskFullWhenTheLastBytesAreWritten_LeavesNoSealedFile()
        {
            GivenADiskThatIsFullAt(SealedPath);
            using var content = new MemoryStream([1, 2, 3]);

            Assert.Throws<IOException>(() => SealedBackupFile.Write(content, SealedPath, Password));

            Assert.That(Path.Exists(SealedPath), Is.False, "The last bytes are written when the file is closed. If that fails, the file is only half written.");
        }

        [Test]
        [Platform("Linux", Reason = "Only Linux has a device that refuses every write as a full disk does.")]
        public void Open_DiskFullWhenTheLastBytesAreWritten_LeavesNoArchive()
        {
            File.WriteAllBytes(SealedPath, ReferenceBackupFile.Write([1, 2, 3], Password));
            GivenADiskThatIsFullAt(ArchivePath);

            Assert.Throws<IOException>(() => SealedBackupFile.Open(SealedPath, ArchivePath, Password));

            Assert.That(Path.Exists(ArchivePath), Is.False, "The last bytes are written when the archive is closed. If that fails, the archive is not whole.");
        }

        // Deleting the path removes only the link, never the device.
        private static void GivenADiskThatIsFullAt(string path) => File.CreateSymbolicLink(path, "/dev/full");

        private void ThenTheFileIsRefusedAndLeavesNoArchive(byte[] file, string password, BackupOpening expected)
        {
            File.WriteAllBytes(SealedPath, file);

            var answer = SealedBackupFile.Open(SealedPath, ArchivePath, password);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(answer, Is.EqualTo(expected));
                Assert.That(File.Exists(ArchivePath), Is.False, "Content of a refused file was left where it can be unpacked.");
            }
        }

        private sealed class ContentThatFailsAfterItsFirstSegment() : MemoryStream(new byte[2 * ReferenceBackupFile.SegmentLength])
        {
            public override int Read(Span<byte> buffer)
            {
                if (Position > ReferenceBackupFile.SegmentLength)
                {
                    throw new IOException("The content cannot be read any further.");
                }

                return base.Read(buffer);
            }
        }
    }
}
