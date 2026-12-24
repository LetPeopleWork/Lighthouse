using Lighthouse.Backend.Startup;
using Microsoft.Extensions.Configuration;

namespace Lighthouse.Backend.Tests.Startup
{
    [TestFixture]
    public class ConfiguredCertificateTest
    {
        [Test]
        public void AFileThatAnotherProgramKeepsLocked_IsRefusedAndNamed()
        {
            var path = Path.GetTempFileName();
            try
            {
                using var otherProgram = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

                AssertRefused(path, "the file cannot be read, perhaps because another program is using it");
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void AFolder_IsRefusedAsOneAndNotAsAMissingPermission()
        {
            var folder = Directory.CreateTempSubdirectory();
            try
            {
                AssertRefused(folder.FullName, "it is a folder, not a file");
            }
            finally
            {
                folder.Delete();
            }
        }

        private static void AssertRefused(string path, string reason)
        {
            var settings = new ConfigurationBuilder()
                .AddInMemoryCollection([KeyValuePair.Create("Certificate:Path", (string?)path)])
                .Build();

            Assert.That(() => ConfiguredCertificate.ReadFrom(settings), Throws.InvalidOperationException.With.Message.EqualTo(
                $"The certificate {path} cannot be used: {reason}. "
                + "Correct Certificate:Path and Certificate:Password, or remove both to run without HTTPS."));
        }
    }
}
