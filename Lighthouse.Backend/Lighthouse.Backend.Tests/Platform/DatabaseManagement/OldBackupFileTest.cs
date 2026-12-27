using Lighthouse.Backend.Platform.DatabaseManagement;

namespace Lighthouse.Backend.Tests.Platform.DatabaseManagement
{
    [TestFixture]
    public class OldBackupFileTest
    {
        private const int LengthOfTheStartBlock = 16;

        private string folder = null!;

        [SetUp]
        public void CreateTheFolder()
        {
            folder = Directory.CreateTempSubdirectory("old-backup-file-test-").FullName;
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            Directory.Delete(folder, recursive: true);
        }

        // A wrong password is not used here: about one in 256 of them decrypts to something without an error.
        [Test]
        public void Decrypt_FileCutInTheMiddleOfABlock_SaysThatPasswordOrFileIsWrong()
        {
            var cutFile = Path.Combine(folder, "cut");
            File.WriteAllBytes(cutFile, new byte[LengthOfTheStartBlock + 5]);

            var thrown = Assert.Throws<InvalidOperationException>(
                () => OldBackupFile.Decrypt(cutFile, Path.Combine(folder, "archive"), "any password"));

            Assert.That(thrown.Message, Is.EqualTo("Failed to decrypt the backup file. The password may be incorrect or the file may be corrupted."));
        }
    }
}
