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
                var settings = new ConfigurationBuilder()
                    .AddInMemoryCollection([KeyValuePair.Create("Certificate:Path", (string?)path)])
                    .Build();

                Assert.That(() => ConfiguredCertificate.ReadFrom(settings), Throws.InvalidOperationException.With.Message.EqualTo(
                    $"The certificate {path} cannot be used: the file cannot be read, perhaps because another program is using it. "
                    + "Correct Certificate:Path and Certificate:Password, or remove both to run without HTTPS."));
            }
            finally
            {
                File.Delete(path);
            }
        }
    }
}
